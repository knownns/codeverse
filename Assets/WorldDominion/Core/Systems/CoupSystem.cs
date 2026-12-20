using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// Hərbi çevriliş sui-qəsdlərinin abstrakt simulyasiyası: yaranma, tərəfdar toplama,
    /// gizlilik, ifşa və həlledici an. Nəticə güc balansı ilə müəyyən olunur.
    /// </summary>
    public class CoupSystem
    {
        readonly World _w;
        public CoupSystem(World w) { _w = w; }

        public const int MaxActivePlots = 2;

        public List<CoupPlot> Active()
        {
            return _w.State.Plots.FindAll(p => p.Stage == PlotStage.Forming || p.Stage == PlotStage.Recruiting || p.Stage == PlotStage.Ready);
        }

        public static bool CanPlot(Person p)
        {
            return p.IsInService && p.Category != PersonCategory.Civil && string.IsNullOrEmpty(p.PlotId);
        }

        /// <summary>Hər növbə çağırılır. Hazır sui-qəsd varsa onu qaytarır (çevriliş cəhdi).</summary>
        public CoupPlot Tick()
        {
            var c = _w.Player;
            float army = c.Get(Indicator.ArmyTrust), stab = c.Get(Indicator.Stability), lead = c.Get(Indicator.MilitaryLeadership);

            if (Active().Count < MaxActivePlots)
            {
                foreach (var p in _w.State.Persons)
                {
                    if (!CanPlot(p) || p.Ambition < 60 || p.Loyalty > 45) continue;
                    double chance = (p.Ambition - 55) / 100.0 * (50 - p.Loyalty) / 50.0
                                    * (1 + (55 - army) / 50.0) * (1 + (55 - stab) / 60.0) * 0.05;
                    if (_w.Rng.Chance(Math.Max(0, chance)))
                    {
                        Form(p);
                        break;
                    }
                }
            }

            CoupPlot ready = null;
            foreach (var plot in Active())
            {
                var leader = _w.Person(plot.LeaderId);
                if (leader == null || !leader.IsInService || leader.PlotId != plot.Id)
                {
                    Abandon(plot, "təşkilatçı oyundan çıxdı");
                    continue;
                }
                // Tərəfdar toplama
                if (plot.MemberIds.Count < 6) TryRecruit(plot, leader);

                // Sədaqətli qalan üzvlər tədricən geri çəkilir
                int avgLoyalty = 0;
                foreach (var id in plot.MemberIds) { var m = _w.Person(id); if (m != null) avgLoyalty += m.Loyalty; }
                avgLoyalty /= Math.Max(1, plot.MemberIds.Count);
                if (avgLoyalty > 62 && _w.Rng.Chance(0.25)) { Abandon(plot, "iştirakçılar geri çəkildi"); continue; }

                float strength = PlotStrength(plot);
                int gain = (int)(strength / 6 + (55 - army) / 8 + (55 - stab) / 10 + (50 - lead) / 12);
                plot.Momentum = World.Clamp(plot.Momentum + Math.Max(1, gain));
                plot.Secrecy = World.Clamp(plot.Secrecy - 1);
                if (plot.Stage == PlotStage.Forming && plot.MemberIds.Count >= 2) plot.Stage = PlotStage.Recruiting;
                if (plot.Stage == PlotStage.Recruiting && plot.Momentum >= 70 && plot.MemberIds.Count >= 3) plot.Stage = PlotStage.Ready;
                if (plot.Stage == PlotStage.Ready && plot.Momentum >= 100 && ready == null) ready = plot;
            }
            return ready;
        }

        public CoupPlot Form(Person leader)
        {
            var plot = new CoupPlot
            {
                Id = _w.NewId("K"),
                LeaderId = leader.Id,
                Stage = PlotStage.Forming,
                FormedDay = _w.State.Day,
                Secrecy = World.Clamp(50 + leader.Discipline / 3),
                Momentum = 5
            };
            plot.MemberIds.Add(leader.Id);
            leader.PlotId = plot.Id;
            _w.State.Plots.Add(plot);
            return plot;
        }

        void TryRecruit(CoupPlot plot, Person leader)
        {
            Person best = null;
            double bestP = 0;
            foreach (var p in _w.State.Persons)
            {
                if (!CanPlot(p)) continue;
                int rel = leader.GetRelation(p.Id);
                if (rel < 10 || p.Loyalty > 60) continue;
                double prob = (60 - p.Loyalty) / 100.0 + rel / 200.0 + p.Ambition / 400.0;
                if (prob > bestP) { bestP = prob; best = p; }
            }
            if (best == null) return;
            if (_w.Rng.Chance(bestP * 0.5))
            {
                plot.MemberIds.Add(best.Id);
                best.PlotId = plot.Id;
                plot.Secrecy = World.Clamp(plot.Secrecy - 4);
            }
            else if (best.Loyalty > 45 && _w.Rng.Chance(0.3))
            {
                // Rədd edən zabit xəbər verə bilər
                new SecuritySystem(_w).Report(leader, CaseType.CoupConspiracy, 55, "Bir zabit ona edilən şübhəli təklif barədə məlumat verib.");
                plot.Secrecy = World.Clamp(plot.Secrecy - 10);
            }
        }

        public void RemoveMember(Person p, string reason)
        {
            var plot = _w.Plot(p.PlotId);
            p.PlotId = null;
            if (plot == null) return;
            plot.MemberIds.Remove(p.Id);
            plot.Momentum = World.Clamp(plot.Momentum - 15);
            if (plot.LeaderId == p.Id || plot.MemberIds.Count == 0)
                Abandon(plot, "təşkilatçı " + reason);
        }

        public void Abandon(CoupPlot plot, string reason)
        {
            plot.Stage = PlotStage.Abandoned;
            foreach (var id in plot.MemberIds)
            {
                var m = _w.Person(id);
                if (m != null && m.PlotId == plot.Id) m.PlotId = null;
            }
            _w.Log(LogCategory.Security, "Gizli qrup dağıldı", "Kəşfiyyat məlumatına görə hərbçilərin qeyri-rəsmi qrupu fəaliyyətini dayandırıb (" + reason + ").");
        }

        public float PlotStrength(CoupPlot plot)
        {
            float s = 0;
            foreach (var id in plot.MemberIds)
            {
                var m = _w.Person(id);
                if (m == null || !m.IsInService) continue;
                s += (2 + PersonnelSystem.CommandWeight(m.Position)) * m.Leadership / 25f;
            }
            return s;
        }

        public float LoyalStrength(CoupPlot plot)
        {
            float s = 0;
            foreach (var m in _w.State.Persons)
            {
                if (!m.IsInService || m.Category == PersonCategory.Civil || m.PlotId == plot.Id) continue;
                s += (1 + PersonnelSystem.CommandWeight(m.Position)) * m.Leadership * m.Loyalty / 2500f;
            }
            var c = _w.Player;
            s += c.Get(Indicator.PublicTrust) / 12f + c.Get(Indicator.ArmyTrust) / 10f + c.Get(Indicator.InstitutionPrestige) / 20f;
            return s;
        }

        /// <summary>Çevriliş cəhdinin həlli. true — hökumət müqavimət göstərdi.</summary>
        public bool Resolve(CoupPlot plot, OptionAction response)
        {
            float rebels = PlotStrength(plot) * _w.Rng.Range(0.8f, 1.25f);
            float loyal = LoyalStrength(plot) * _w.Rng.Range(0.8f, 1.25f);
            switch (response)
            {
                case OptionAction.SuppressCoup: loyal *= 1.25f; break;
                case OptionAction.AppealToPublic: loyal += _w.Player.Get(Indicator.PublicTrust) / 6f; break;
                case OptionAction.NegotiateCoup:
                    rebels *= 0.7f;
                    _w.ApplyPlayer(Indicator.GovernmentDurability, -6);
                    break;
                case OptionAction.StepDown:
                    plot.Stage = PlotStage.Executed;
                    EndGame("Prezident hərbi rəhbərliyin təzyiqi ilə könüllü istefa verdi.");
                    return false;
            }

            plot.Stage = PlotStage.Executed;
            if (rebels > loyal)
            {
                EndGame("Hərbi çevriliş nəticəsində hökumət devrildi. Hakimiyyət " + _w.TitleOf(_w.Person(plot.LeaderId)) + " başçılıq etdiyi hərbi şuraya keçdi.");
                return false;
            }

            // Uğursuz qiyam
            var c = _w.State.PlayerCountryCode;
            _w.ApplyPlayer(Indicator.Stability, -10);
            _w.ApplyPlayer(Indicator.ArmyTrust, -6);
            _w.ApplyPlayer(Indicator.InternationalRelations, -4);
            _w.ApplyPlayer(Indicator.Economy, -3);
            _w.Apply(c, World.Fx(Indicator.Stability, 8, 2, 6), "qiyamdan sonra bərpa");
            _w.Apply(c, World.Fx(Indicator.PublicTrust, response == OptionAction.AppealToPublic ? 6 : 3, 1, 4), "hökumətə dəstək");

            var inv = new InvestigationSystem(_w);
            var sec = new SecuritySystem(_w);
            var ids = new List<string>(plot.MemberIds);
            foreach (var id in ids)
            {
                var m = _w.Person(id);
                if (m == null) continue;
                if (_w.Rng.Chance(0.15)) { m.Status = PersonStatus.Fled; m.Position = Position.None; m.PlotId = null; _w.AddService(m, "Uğursuz qiyamdan sonra ölkədən qaçıb"); continue; }
                var i = inv.Open(m, CaseType.CoupConspiracy, "Uğursuz çevriliş cəhdi");
                i.Stage = InvestigationStage.Preliminary;
                sec.Detain(m);
                m.Position = Position.None;
                m.PlotId = null;
            }
            _w.Log(LogCategory.Event, "Uğursuz qiyam", "Çevriliş cəhdi dəf edildi. İştirakçılar barəsində istintaq başlandı.");
            new PersonnelSystem(_w).FillVacancies();
            return true;
        }

        void EndGame(string reason)
        {
            _w.State.GameOver = true;
            _w.State.GameOverReason = reason;
            var pc = _w.Player;
            pc.GovernmentChanges++;
            pc.LastCoupTurn = _w.State.Turn;
            _w.Log(LogCategory.Event, "Hökumət dəyişdi", reason);
        }
    }
}
