using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// Hərbi və mülki məhkəmələr. Məhkəmə hökmü sübutlara əsasən müstəqil çıxarır;
    /// təqsirli bilindikdə oyunçu qanunla nəzərdə tutulmuş tədbirlərdən birini seçir.
    /// </summary>
    public class CourtSystem
    {
        readonly World _w;
        public CourtSystem(World w) { _w = w; }

        public const int SanctionDeadlineDays = 28;

        public CourtCase File(Investigation inv)
        {
            var s = _w.Person(inv.SuspectId);
            var court = s != null && s.Category != PersonCategory.Civil ? CourtType.Military : CourtType.Civil;
            var c = new CourtCase
            {
                Id = _w.NewId("C"),
                InvestigationId = inv.Id,
                DefendantId = inv.SuspectId,
                Court = court,
                Charge = inv.Type,
                Verdict = Verdict.Pending,
                FiledDay = _w.State.Day,
                HearingDay = _w.State.Day + 7 * _w.Rng.Range(2, 5),
                EvidenceScore = Math.Max(0, inv.LegalScore)
            };
            _w.State.CourtCases.Add(c);
            _w.Log(LogCategory.Court, Loc.Name(court) + ": iş qəbul edildi",
                _w.NameOf(c.DefendantId) + " — " + Loc.Name(c.Charge) + ". Məhkəmə iclası: " + Loc.Date(c.HearingDay));
            return c;
        }

        /// <summary>Hər növbə: vaxtı çatmış iclaslar keçirilir.</summary>
        public List<CourtCase> Tick()
        {
            var decided = new List<CourtCase>();
            foreach (var c in _w.State.CourtCases)
            {
                if (c.Verdict == Verdict.Pending && _w.State.Day >= c.HearingDay)
                {
                    Decide(c);
                    decided.Add(c);
                }
                else if (c.Verdict == Verdict.Guilty && c.Sanction == Sanction.None && _w.State.Day - c.DecidedDay > SanctionDeadlineDays)
                {
                    ApplySanction(c, Sanction.Dismissal);
                }
            }
            return decided;
        }

        public void Decide(CourtCase c)
        {
            var inv = _w.Investigation(c.InvestigationId);
            var s = _w.Person(c.DefendantId);
            bool truth = inv != null && inv.SuspectActuallyGuilty;

            // Məhkəmənin qərarı yalnız sübut balına əsaslanır (oyunçu müdaxilə edə bilmir)
            double pGuilty = Math.Max(0.03, Math.Min(0.97, (c.EvidenceScore - 30) / 45.0));
            if (_w.Rng.Chance(pGuilty)) c.Verdict = Verdict.Guilty;
            else c.Verdict = c.EvidenceScore < 30 ? Verdict.ChargesDismissed : Verdict.Acquittal;
            c.DecidedDay = _w.State.Day;

            if (c.Verdict == Verdict.Guilty)
            {
                c.Summary = "Məhkəmə təqdim olunan sübutları kifayət hesab etdi və şəxsi təqsirli bildi. Tədbir seçilməlidir.";
                _w.ApplyPlayer(Indicator.InstitutionPrestige, 2);
                _w.ApplyPlayer(Indicator.PublicTrust, c.Charge == CaseType.Corruption || c.Charge == CaseType.BudgetViolation ? 2 : 1);
                if (!truth)
                {
                    // Səhv hökm: qısa müddətdə görünmür, lakin uzunmüddətli etimadı aşındırır
                    _w.Apply(_w.State.PlayerCountryCode, World.Fx(Indicator.InstitutionPrestige, -6, 6, 8), "səhv hökm");
                    _w.Apply(_w.State.PlayerCountryCode, World.Fx(Indicator.ArmyTrust, -3, 6, 6), "səhv hökm");
                }
            }
            else
            {
                c.Summary = c.Verdict == Verdict.ChargesDismissed
                    ? "Məhkəmə ittihamı sübutsuz hesab edərək rədd etdi."
                    : "Məhkəmə təqsiri sübut olunmamış hesab edərək bəraət hökmü çıxardı.";
                if (s != null)
                {
                    if (s.Status == PersonStatus.Detained) new SecuritySystem(_w).Release(s, "məhkəmə qərarı");
                    s.Status = PersonStatus.Active;
                    s.Suspicion = World.Clamp(s.Suspicion - 25);
                    s.Loyalty = World.Clamp(s.Loyalty - (truth ? 10 : 15));
                    s.Ambition = World.Clamp(s.Ambition + 5);
                    _w.AddService(s, Loc.Name(c.Verdict) + " (" + Loc.Name(c.Court) + ")");
                }
                if (!truth)
                {
                    // Əsassız ittiham
                    _w.ApplyPlayer(Indicator.InstitutionPrestige, -3);
                    _w.ApplyPlayer(Indicator.PublicTrust, -1.5f);
                    if (s != null && s.Category != PersonCategory.Civil)
                    {
                        _w.ApplyPlayer(Indicator.ArmyTrust, -4);
                        _w.ApplyPlayer(Indicator.MilitaryLeadership, -3);
                    }
                    if (s != null) new PersonnelSystem(_w).ReactAllies(s, -6);
                    _w.Log(LogCategory.Court, "Əsassız ittiham", "İttihamın əsassız çıxması dövlət institutlarına və ordunun etimadına zərər vurdu.");
                }
                else _w.ApplyPlayer(Indicator.PublicTrust, -1);
            }
            _w.Log(LogCategory.Court, Loc.Name(c.Court) + ": hökm", _w.NameOf(c.DefendantId) + " — " + Loc.Name(c.Verdict));
        }

        public List<Sanction> AvailableSanctions(CourtCase c)
        {
            var r = new List<Sanction> { Sanction.Disciplinary, Sanction.Dismissal, Sanction.Retirement };
            var s = _w.Person(c.DefendantId);
            if (s != null && s.Category != PersonCategory.Civil && s.Rank > Rank.Lieutenant) r.Insert(1, Sanction.Demotion);
            r.Add(Sanction.CourtSentence);
            return r;
        }

        public static string SanctionHint(CaseType charge, Sanction s)
        {
            bool severe = charge == CaseType.CoupConspiracy || charge == CaseType.InformationLeak;
            switch (s)
            {
                case Sanction.Disciplinary: return severe ? "Cinayətin ağırlığına uyğun deyil — sabitlik və etimad azala bilər." : "Yumşaq tədbir; ordu tərəfindən müsbət qarşılanar.";
                case Sanction.Demotion: return "Xidmətdə qalır, lakin narazılığı artır.";
                case Sanction.Dismissal: return "Vəzifə boşalır; tərəfdarlarının sədaqəti azalır.";
                case Sanction.Retirement: return "Yumşaq ayrılıq; tərəfdarların reaksiyası zəifdir.";
                case Sanction.CourtSentence: return severe ? "Qanunun aliliyini nümayiş etdirir, potensial sui-qəsdçiləri çəkindirir." : "Sərt tədbir; korrupsiyaya qarşı mübarizədə ictimai dəstək.";
            }
            return "";
        }

        public bool ApplySanction(CourtCase c, Sanction sanction)
        {
            if (c.Verdict != Verdict.Guilty || c.Sanction != Sanction.None || sanction == Sanction.None) return false;
            var s = _w.Person(c.DefendantId);
            var pers = new PersonnelSystem(_w);
            c.Sanction = sanction;
            bool severe = c.Charge == CaseType.CoupConspiracy || c.Charge == CaseType.InformationLeak;

            if (s != null)
            {
                if (s.Status == PersonStatus.Detained) { s.DetainedSinceDay = -1; }
                switch (sanction)
                {
                    case Sanction.Disciplinary:
                        s.Status = PersonStatus.Active;
                        pers.Warn(s, "Məhkəmə qərarı ilə intizam tənbehi: " + Loc.Name(c.Charge));
                        _w.ApplyPlayer(Indicator.ArmyTrust, 0.5f);
                        if (severe) { _w.ApplyPlayer(Indicator.Stability, -3); _w.ApplyPlayer(Indicator.GovernmentDurability, -2); }
                        break;
                    case Sanction.Demotion:
                        s.Status = PersonStatus.Active;
                        s.Position = Position.None;
                        pers.ChangeRank(s, -2);
                        break;
                    case Sanction.Dismissal:
                        pers.Dismiss(s, true, "məhkəmə qərarı");
                        break;
                    case Sanction.Retirement:
                        pers.Retire(s, "məhkəmə qərarı");
                        break;
                    case Sanction.CourtSentence:
                        s.Status = PersonStatus.Convicted;
                        s.Position = Position.None;
                        if (!string.IsNullOrEmpty(s.PlotId)) new CoupSystem(_w).RemoveMember(s, "məhkum edildi");
                        if (_w.State.Agency.HeadId == s.Id) _w.State.Agency.HeadId = null;
                        pers.ReactAllies(s, -5);
                        _w.ApplyPlayer(Indicator.InstitutionPrestige, 1);
                        if (severe) _w.Apply(_w.State.PlayerCountryCode, World.Fx(Indicator.Stability, 4, 0, 4), "çəkindirmə");
                        else _w.ApplyPlayer(Indicator.PublicTrust, 2);
                        if (s.Category == PersonCategory.Military) _w.ApplyPlayer(Indicator.ArmyTrust, -1);
                        _w.AddService(s, "Məhkəmə tərəfindən qanuni cəza təyin edilib (" + Loc.Name(c.Charge) + ")");
                        break;
                }
            }
            _w.Log(LogCategory.Court, "Tədbir tətbiq edildi", _w.NameOf(c.DefendantId) + " — " + Loc.Name(sanction));
            _w.Record("sanction", c.Id, sanction.ToString());
            return true;
        }
    }
}
