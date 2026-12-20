using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>Dövlət təhlükəsizliyi və hərbi əks-kəşfiyyat qurumu.</summary>
    public class SecuritySystem
    {
        readonly World _w;
        public SecuritySystem(World w) { _w = w; }

        /// <summary>Qanunla icazə verilən maksimum saxlanılma müddəti (gün) məhkəmə qərarı olmadan.</summary>
        public const int MaxDetentionDays = 90;

        public SecurityAgency Agency { get { return _w.State.Agency; } }

        public Person Head { get { return _w.Person(Agency.HeadId); } }

        /// <summary>Qurumun ümumi imkanı (0-100): rəhbərin keyfiyyəti və büdcə.</summary>
        public int Capability()
        {
            var h = Head;
            float headScore = h == null ? 25 : (h.Experience * 0.4f + h.Leadership * 0.3f + h.Reliability * 0.3f);
            // Sui-qəsddə iştirak edən rəhbər qurumu daxildən zəiflədir
            if (h != null && !string.IsNullOrEmpty(h.PlotId)) headScore *= 0.4f;
            float v = headScore * 0.6f + Agency.Budget * 0.4f;
            return World.Clamp((int)v);
        }

        float FocusBonus(CaseType t)
        {
            switch (Agency.Focus)
            {
                case AgencyFocus.Balanced: return 1.0f;
                case AgencyFocus.StateSecurity: return t == CaseType.CoupConspiracy ? 1.5f : 0.85f;
                case AgencyFocus.Counterintelligence: return t == CaseType.CoupConspiracy || t == CaseType.InformationLeak ? 1.35f : 0.8f;
                case AgencyFocus.InternalInvestigations: return t == CaseType.AbuseOfOffice || t == CaseType.Insubordination ? 1.5f : 0.85f;
                case AgencyFocus.InformationProtection: return t == CaseType.InformationLeak ? 1.8f : 0.8f;
                case AgencyFocus.AntiCorruption: return t == CaseType.Corruption || t == CaseType.BudgetViolation ? 1.6f : 0.8f;
            }
            return 1f;
        }

        public void SetBudget(int budget)
        {
            budget = World.Clamp(budget);
            int diff = budget - Agency.Budget;
            Agency.Budget = budget;
            // Büdcə artımı iqtisadiyyata, kəskin artım isə açıqlıq qiymətləndirməsinə təsir edir
            if (diff > 0) _w.ApplyPlayer(Indicator.Economy, -diff * 0.06f);
            else _w.ApplyPlayer(Indicator.Economy, -diff * 0.03f);
            if (budget > 80) _w.ApplyPlayer(Indicator.InternationalRelations, -0.5f);
            _w.Record("agency_budget", null, null, budget);
        }

        public void SetFocus(AgencyFocus f)
        {
            Agency.Focus = f;
            _w.Log(LogCategory.Security, "Prioritet dəyişdi", "Təhlükəsizlik qurumunun prioriteti: " + Loc.Name(f));
            _w.Record("agency_focus", f.ToString());
        }

        public bool AppointHead(Person p)
        {
            if (p == null || !p.IsInService) return false;
            var old = Head;
            if (old == p) return false;
            new PersonnelSystem(_w).Appoint(p, Position.SecurityChief);
            Agency.HeadId = p.Id;
            if (p.Category != PersonCategory.Security)
            {
                _w.ApplyPlayer(Indicator.InstitutionPrestige, -2);
                _w.Log(LogCategory.Security, "Kənar təyinat", "Təhlükəsizlik qurumuna kənardan rəhbər təyin edildi — kollektivdə narazılıq.");
            }
            return true;
        }

        public void DismissHead(string reason)
        {
            var h = Head;
            if (h == null) return;
            h.Position = Position.None;
            _w.AddService(h, "Təhlükəsizlik xidmətinin rəisi vəzifəsindən azad edilib: " + reason);
            h.Loyalty = World.Clamp(h.Loyalty - 15);
            Agency.HeadId = null;
            _w.ApplyPlayer(Indicator.InstitutionPrestige, -1);
            _w.Log(LogCategory.Security, "Rəhbər azad edildi", _w.TitleOf(h) + " — " + reason);
            _w.Record("agency_dismiss_head", h.Id, reason);
        }

        // ------------------------------------------------------------ kəşfiyyat dövrü

        /// <summary>Hər növbə: gizli həqiqətə əsasən kəşfiyyat məlumatı toplanır.</summary>
        public void Tick()
        {
            int cap = Capability();
            double baseP = cap / 100.0 * 0.22;
            foreach (var p in _w.State.Persons)
            {
                if (!p.IsInService || p.Id == Agency.HeadId) continue;

                if (!string.IsNullOrEmpty(p.PlotId))
                {
                    var plot = _w.Plot(p.PlotId);
                    double secrecy = plot != null ? plot.Secrecy / 100.0 : 0.7;
                    if (_w.Rng.Chance(baseP * FocusBonus(CaseType.CoupConspiracy) * (1.2 - secrecy)))
                        Report(p, CaseType.CoupConspiracy, 35 + cap / 3,
                            "Qeyri-rəsmi görüşlərdə hərbi rəhbərliyin dəyişdirilməsi müzakirə olunur.");
                }
                if (p.Corruption > 65 && _w.Rng.Chance(baseP * 0.5 * FocusBonus(CaseType.Corruption)))
                {
                    bool budget = p.Category == PersonCategory.Military || p.Position == Position.DefenseMinister;
                    Report(p, budget ? CaseType.BudgetViolation : CaseType.Corruption, 30 + cap / 3,
                        budget ? "Hərbi satınalmalarda qiymət şişirdilməsi əlamətləri." : "Gəlirlərlə uyğun gəlməyən əmlak əldə edilməsi.");
                }
                if (p.Leaker && _w.Rng.Chance(baseP * 0.6 * FocusBonus(CaseType.InformationLeak)))
                    Report(p, CaseType.InformationLeak, 30 + cap / 3, "Məxfi sənədlərə qeyri-adi müraciətlər qeydə alınıb.");

                // Yalan siqnallar: zəif qurum günahsız insanlar haqqında da məlumat gətirir
                if (_w.Rng.Chance((100 - cap) / 100.0 * 0.006))
                {
                    var t = (CaseType)_w.Rng.Range(0, 5);
                    Report(p, t, 15 + _w.Rng.Range(0, 25), "Təsdiqlənməmiş anonim məlumat daxil olub.");
                }
            }

            if (Agency.Focus == AgencyFocus.InformationProtection) Agency.LeaksPrevented += _w.Rng.Chance(0.3) ? 1 : 0;
            CheckDetentions();
            if (_w.State.Intel.Count > 200) _w.State.Intel.RemoveRange(0, _w.State.Intel.Count - 200);
        }

        public IntelReport Report(Person p, CaseType topic, int confidence, string text)
        {
            // Eyni mövzuda aktiv hesabat varsa yalnız etimad artır
            foreach (var r in _w.State.Intel)
            {
                if (r.PersonId == p.Id && r.Topic == topic && !r.Actioned)
                {
                    r.Confidence = World.Clamp(r.Confidence + 10);
                    p.Suspicion = World.Clamp(p.Suspicion + 5);
                    return r;
                }
            }
            var rep = new IntelReport
            {
                Id = _w.NewId("R"),
                Day = _w.State.Day,
                PersonId = p.Id,
                Topic = topic,
                Confidence = World.Clamp(confidence),
                Text = text
            };
            _w.State.Intel.Add(rep);
            p.Suspicion = World.Clamp(p.Suspicion + 8);
            _w.Log(LogCategory.Security, "Kəşfiyyat məlumatı", _w.TitleOf(p) + ": " + Loc.Name(topic) + " (etimad " + rep.Confidence + "%)");
            return rep;
        }

        // ------------------------------------------------------------ saxlanılma

        public string Detain(Person p)
        {
            if (p == null) return "Şəxs tapılmadı.";
            if (p.Status == PersonStatus.Detained) return "Şəxs artıq saxlanılıb.";
            Investigation inv = null;
            foreach (var i in _w.State.Investigations)
                if (i.SuspectId == p.Id && i.Outcome == InvestigationOutcome.Open && i.Stage >= InvestigationStage.Preliminary) inv = i;
            if (inv == null)
                return "Qanuni əsas yoxdur: saxlanılma üçün ilkin araşdırma mərhələsini keçmiş aktiv istintaq tələb olunur.";
            p.Status = PersonStatus.Detained;
            p.DetainedSinceDay = _w.State.Day;
            p.LawyerAccess = true;
            _w.AddService(p, "İstintaq çərçivəsində saxlanılıb (" + Loc.Name(inv.Type) + ")");
            int weight = PersonnelSystem.CommandWeight(p.Position);
            if (weight >= 6) _w.ApplyPlayer(Indicator.MilitaryLeadership, -2);
            _w.Log(LogCategory.Security, "Saxlanılma", _w.TitleOf(p) + " istintaq çərçivəsində saxlanıldı.");
            _w.Record("detain", p.Id);
            return null;
        }

        public void Release(Person p, string reason)
        {
            if (p == null || p.Status != PersonStatus.Detained) return;
            p.Status = HasOpenInvestigation(p) ? PersonStatus.UnderInvestigation : PersonStatus.Active;
            p.DetainedSinceDay = -1;
            _w.AddService(p, "Saxlanılmadan azad edilib: " + reason);
            _w.Log(LogCategory.Security, "Azad edilmə", _w.TitleOf(p) + " — " + reason);
            _w.Record("release", p.Id, reason);
        }

        public bool HasOpenInvestigation(Person p)
        {
            foreach (var i in _w.State.Investigations)
                if (i.SuspectId == p.Id && i.Outcome == InvestigationOutcome.Open) return true;
            return false;
        }

        public int DetentionDays(Person p)
        {
            return p.DetainedSinceDay < 0 ? 0 : _w.State.Day - p.DetainedSinceDay;
        }

        void CheckDetentions()
        {
            foreach (var p in _w.State.Persons)
            {
                if (p.Status != PersonStatus.Detained) continue;
                bool awaitingCourt = false;
                foreach (var c in _w.State.CourtCases)
                    if (c.DefendantId == p.Id && c.Verdict == Verdict.Pending) awaitingCourt = true;
                if (awaitingCourt) continue;
                int days = DetentionDays(p);
                if (days > MaxDetentionDays)
                {
                    // Qanuni müddət bitdikdə şəxs avtomatik azad edilir
                    _w.ApplyPlayer(Indicator.InstitutionPrestige, -3);
                    _w.ApplyPlayer(Indicator.InternationalRelations, -2);
                    Release(p, "qanuni saxlanılma müddəti bitdi");
                }
                else if (!p.LawyerAccess)
                {
                    _w.ApplyPlayer(Indicator.InstitutionPrestige, -0.5f);
                    _w.ApplyPlayer(Indicator.InternationalRelations, -0.3f);
                }
            }
        }

        public List<Person> Detained()
        {
            var r = new List<Person>();
            foreach (var p in _w.State.Persons) if (p.Status == PersonStatus.Detained) r.Add(p);
            return r;
        }

        public void SetLawyerAccess(Person p, bool access)
        {
            p.LawyerAccess = access;
            if (!access)
            {
                _w.ApplyPlayer(Indicator.InstitutionPrestige, -2);
                _w.Log(LogCategory.Security, "Hüquqi müdafiə məhdudlaşdırıldı", _w.TitleOf(p) + " üçün vəkil görüşləri dayandırıldı. Bu, prosessual pozuntu sayılır.");
            }
            _w.Record("lawyer", p.Id, null, access ? 1 : 0);
        }
    }
}
