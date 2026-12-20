using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// Səkkiz mərhələli istintaq prosesi. Bütün addımlar qanuni prosedura əsaslanır:
    /// sübutların yoxlanılması, könüllü ifadələr və hüquqi müdafiə.
    /// </summary>
    public class InvestigationSystem
    {
        readonly World _w;
        public InvestigationSystem(World w) { _w = w; }

        public const int MaxTestimonies = 3;

        public static bool IsGuiltyInTruth(World w, Person p, CaseType t)
        {
            switch (t)
            {
                case CaseType.CoupConspiracy: return !string.IsNullOrEmpty(p.PlotId);
                case CaseType.Corruption: return p.Corruption > 60;
                case CaseType.BudgetViolation: return p.Corruption > 60;
                case CaseType.InformationLeak: return p.Leaker;
                case CaseType.AbuseOfOffice: return p.Corruption > 55 || p.Discipline < 30;
                case CaseType.Insubordination: return p.Loyalty < 35 && p.Discipline < 45;
            }
            return false;
        }

        public static EvidenceTopic[] RelevantTopics(CaseType t)
        {
            switch (t)
            {
                case CaseType.CoupConspiracy: return new[] { EvidenceTopic.Meetings, EvidenceTopic.Communications, EvidenceTopic.Orders };
                case CaseType.Corruption: return new[] { EvidenceTopic.Finances, EvidenceTopic.Documents };
                case CaseType.BudgetViolation: return new[] { EvidenceTopic.Finances, EvidenceTopic.Documents, EvidenceTopic.Orders };
                case CaseType.InformationLeak: return new[] { EvidenceTopic.Documents, EvidenceTopic.Communications };
                case CaseType.AbuseOfOffice: return new[] { EvidenceTopic.Orders, EvidenceTopic.Finances };
                case CaseType.Insubordination: return new[] { EvidenceTopic.Orders, EvidenceTopic.Meetings };
            }
            return new[] { EvidenceTopic.Documents };
        }

        public Investigation ActiveFor(Person p)
        {
            foreach (var i in _w.State.Investigations)
                if (i.SuspectId == p.Id && i.Outcome == InvestigationOutcome.Open) return i;
            return null;
        }

        public Investigation Open(Person suspect, CaseType type, string source)
        {
            if (suspect == null) return null;
            var existing = ActiveFor(suspect);
            if (existing != null) return existing;

            bool guilty = IsGuiltyInTruth(_w, suspect, type);
            var inv = new Investigation
            {
                Id = _w.NewId("I"),
                SuspectId = suspect.Id,
                Type = type,
                Stage = InvestigationStage.Report,
                Outcome = InvestigationOutcome.Open,
                OpenedDay = _w.State.Day,
                Source = source,
                SuspectActuallyGuilty = guilty,
                LawyerPresent = suspect.LawyerAccess
            };
            _w.State.Investigations.Add(inv);
            suspect.InvestigationIds.Add(inv.Id);
            if (suspect.Status == PersonStatus.Active) suspect.Status = PersonStatus.UnderInvestigation;
            _w.AddService(suspect, "Barəsində istintaq başlanıb: " + Loc.Name(type));
            suspect.Suspicion = World.Clamp(suspect.Suspicion + 10);

            if (!guilty) suspect.Loyalty = World.Clamp(suspect.Loyalty - 5);
            if (!string.IsNullOrEmpty(suspect.PlotId))
            {
                var plot = _w.Plot(suspect.PlotId);
                if (plot != null) { plot.Secrecy = World.Clamp(plot.Secrecy - 15); plot.Momentum = World.Clamp(plot.Momentum + 10); }
            }
            foreach (var r in _w.State.Intel) if (r.PersonId == suspect.Id && r.Topic == type) r.Actioned = true;
            new SecuritySystem(_w).Agency.OperationsCompleted++;
            if (type == CaseType.Corruption || type == CaseType.BudgetViolation) _w.State.Agency.CorruptionCasesOpened++;

            _w.Log(LogCategory.Investigation, "İstintaq başlandı", _w.TitleOf(suspect) + " — " + Loc.Name(type) + ". Mənbə: " + source);
            _w.Record("investigation_open", suspect.Id, type.ToString());
            return inv;
        }

        public bool CanAdvance(Investigation inv, out string reason)
        {
            reason = null;
            if (inv.Outcome != InvestigationOutcome.Open) { reason = "İstintaq bağlanıb."; return false; }
            switch (inv.Stage)
            {
                case InvestigationStage.Preliminary:
                    if (inv.Evidence.Count == 0) { reason = "Əvvəlcə ilkin araşdırma aparın (sübut toplayın)."; return false; }
                    break;
                case InvestigationStage.EvidenceReview:
                    foreach (var e in inv.Evidence)
                        if (e.State == EvidenceState.Unchecked) { reason = "Bütün sübutlar ekspertizadan keçməlidir."; return false; }
                    break;
                case InvestigationStage.Witnesses:
                    if (inv.Testimonies.Count == 0 && WitnessCandidates(inv).Count > 0) { reason = "Ən azı bir şahid ifadəsi alın."; return false; }
                    break;
                case InvestigationStage.Interrogation:
                    if (inv.Transcript.Count < 3 && !inv.SuspectSilent) { reason = "Dindirmə ən azı üç sualdan ibarət olmalıdır."; return false; }
                    break;
                case InvestigationStage.LegalAssessment:
                    if (inv.LegalScore < 0) { reason = "Hüquqi qiymətləndirmə aparılmayıb."; return false; }
                    break;
                case InvestigationStage.Conclusion:
                case InvestigationStage.Finished:
                    reason = "Yekun qərar verilməlidir: məhkəməyə göndərmək və ya işi bağlamaq.";
                    return false;
            }
            return true;
        }

        public bool Advance(Investigation inv)
        {
            string reason;
            if (!CanAdvance(inv, out reason)) return false;
            inv.Stage = (InvestigationStage)((int)inv.Stage + 1);
            _w.Record("investigation_advance", inv.Id, inv.Stage.ToString());
            return true;
        }

        // -------------------------------------------------------- 2. İlkin araşdırma

        public void GatherEvidence(Investigation inv)
        {
            if (inv.Stage != InvestigationStage.Preliminary || inv.Evidence.Count > 0) return;
            var sec = new SecuritySystem(_w);
            int cap = sec.Capability();
            var topics = RelevantTopics(inv.Type);
            int count = 3 + (cap > 60 ? 1 : 0) + _w.Rng.Range(0, 2);
            for (int k = 0; k < count; k++)
            {
                var topic = k < topics.Length ? topics[k] : (EvidenceTopic)_w.Rng.Range(0, 5);
                bool genuine = inv.SuspectActuallyGuilty
                    ? _w.Rng.Chance(0.55 + cap / 300.0)
                    : _w.Rng.Chance(0.05);
                inv.Evidence.Add(new Evidence
                {
                    Id = _w.NewId("E"),
                    Topic = topic,
                    Description = EvidenceText(inv.Type, topic, genuine),
                    PointsToGuilt = genuine,
                    Weight = genuine ? _w.Rng.Range(10, 26) : _w.Rng.Range(4, 14),
                    State = EvidenceState.Unchecked
                });
            }
            _w.Log(LogCategory.Investigation, "İlkin araşdırma", inv.Evidence.Count + " material toplandı (" + _w.NameOf(inv.SuspectId) + ").");
            _w.Record("investigation_gather", inv.Id);
        }

        string EvidenceText(CaseType type, EvidenceTopic topic, bool genuine)
        {
            switch (topic)
            {
                case EvidenceTopic.Finances:
                    return genuine ? "Bank hesabları: bəyan edilməmiş vəsait hərəkəti" : "Qohumun adına qeydə alınmış əmlak barədə məlumat";
                case EvidenceTopic.Communications:
                    return genuine ? "Məhkəmə icazəsi ilə əldə edilmiş yazışmalar" : "Anonim mənbədən daxil olmuş ekran görüntüləri";
                case EvidenceTopic.Meetings:
                    return genuine ? "Qeyri-rəsmi görüşlərin şahidlər tərəfindən təsdiqlənmiş siyahısı" : "Restoranda görüş barədə yoxlanılmamış xəbər";
                case EvidenceTopic.Documents:
                    return genuine
                        ? (type == CaseType.InformationLeak ? "Məxfi sənədlərə giriş jurnalında uyğunsuzluq" : "Saxtalaşdırılmış hesabat sənədləri")
                        : "Natamam surət, mənşəyi aydın deyil";
                case EvidenceTopic.Orders:
                    return genuine ? "Rəsmi qaydaya zidd verilmiş yazılı əmrlər" : "Şifahi əmr barədə ziddiyyətli məlumat";
            }
            return "Material";
        }

        // -------------------------------------------------------- 3. Sübutların yoxlanılması

        public void VerifyEvidence(Investigation inv, string evidenceId)
        {
            if (inv.Stage != InvestigationStage.EvidenceReview) return;
            var e = inv.Evidence.Find(x => x.Id == evidenceId);
            if (e == null || e.State != EvidenceState.Unchecked) return;
            int cap = new SecuritySystem(_w).Capability();
            if (e.PointsToGuilt)
                e.State = _w.Rng.Chance(0.75 + cap / 400.0) ? EvidenceState.Verified : EvidenceState.Unreliable;
            else
                e.State = _w.Rng.Chance(0.85 + cap / 700.0) ? EvidenceState.Unreliable : EvidenceState.Verified;
            _w.Record("evidence_verify", inv.Id, e.Id);
        }

        // -------------------------------------------------------- 4. Şahidlər

        public List<Person> WitnessCandidates(Investigation inv)
        {
            var suspect = _w.Person(inv.SuspectId);
            var r = new List<Person>();
            if (suspect == null) return r;
            foreach (var rel in suspect.Relations)
            {
                if (Math.Abs(rel.Value) < 15) continue;
                var o = _w.Person(rel.OtherId);
                if (o == null || o.Status == PersonStatus.Fled || inv.InterviewedWitnessIds.Contains(o.Id)) continue;
                r.Add(o);
            }
            // Vəzifə üzrə həmkarlar
            foreach (var o in _w.State.Persons)
            {
                if (r.Count >= 6) break;
                if (o == suspect || !o.IsInService || r.Contains(o) || inv.InterviewedWitnessIds.Contains(o.Id)) continue;
                if (o.Category == suspect.Category && _w.Rng.Chance(0.3)) r.Add(o);
            }
            return r;
        }

        public Testimony TakeTestimony(Investigation inv, string witnessId)
        {
            if (inv.Stage != InvestigationStage.Witnesses || inv.Testimonies.Count >= MaxTestimonies) return null;
            var w = _w.Person(witnessId);
            var s = _w.Person(inv.SuspectId);
            if (w == null || s == null || inv.InterviewedWitnessIds.Contains(w.Id)) return null;
            inv.InterviewedWitnessIds.Add(w.Id);

            int rel = w.GetRelation(s.Id);
            bool sameplot = !string.IsNullOrEmpty(w.PlotId) && w.PlotId == s.PlotId;
            bool incriminating;
            string text;
            if (sameplot)
            {
                incriminating = false;
                text = "Şübhəli ilə yalnız xidməti münasibətlərim olub, heç bir qeyri-adi davranış görməmişəm.";
            }
            else if (inv.SuspectActuallyGuilty)
            {
                double p = 0.45 + (rel < 0 ? 0.25 : -0.15) + w.Reliability / 400.0;
                incriminating = _w.Rng.Chance(p);
                text = incriminating ? IncriminatingText(inv.Type) : "Konkret faktlardan xəbərim yoxdur, lakin son vaxtlar o, gərgin görünürdü.";
            }
            else
            {
                // Düşmənçilik edən şahid əsassız ittiham irəli sürə bilər
                incriminating = rel < -40 && _w.Rng.Chance(0.35);
                text = incriminating ? "Məncə, o, nəsə gizlədir. Davranışı şübhəlidir." : "Onu vicdanlı əməkdaş kimi tanıyıram, ittihamlar mənə əsassız görünür.";
            }
            int cred = World.Clamp(w.Reliability - (rel < -40 ? 25 : 0) - (sameplot ? 30 : 0));
            var t = new Testimony { WitnessId = w.Id, Text = text, Credibility = cred, Incriminating = incriminating, Day = _w.State.Day };
            inv.Testimonies.Add(t);
            _w.Record("testimony", inv.Id, w.Id);
            return t;
        }

        static string IncriminatingText(CaseType t)
        {
            switch (t)
            {
                case CaseType.CoupConspiracy: return "Bir neçə komandirlə gecə saatlarında qeyri-rəsmi görüşlər keçirdiyinin şahidi olmuşam.";
                case CaseType.Corruption: return "Podratçılardan şəxsi hədiyyələr qəbul etdiyini görmüşəm.";
                case CaseType.BudgetViolation: return "Satınalma sənədlərini mənim iştirakım olmadan təsdiqləyirdi, məbləğlər bazar qiymətindən yüksək idi.";
                case CaseType.InformationLeak: return "İş saatlarından sonra məxfi arxivdə qaldığını bir neçə dəfə görmüşəm.";
                case CaseType.AbuseOfOffice: return "Tabeliyindəki əməkdaşlara qanunsuz göstərişlər verirdi.";
                case CaseType.Insubordination: return "Qərargahın əmrlərini bilərəkdən icra etmədiyini açıq deyirdi.";
            }
            return "Şübhəli hərəkətlər görmüşəm.";
        }

        // -------------------------------------------------------- 6. Hüquqi qiymətləndirmə

        public int Assess(Investigation inv)
        {
            if (inv.Stage != InvestigationStage.LegalAssessment) return inv.LegalScore;
            float score = 0;
            int verified = 0, unreliable = 0;
            foreach (var e in inv.Evidence)
            {
                if (e.State == EvidenceState.Verified) { score += e.Weight; verified++; }
                else if (e.State == EvidenceState.Unreliable) { score -= 3; unreliable++; }
            }
            foreach (var t in inv.Testimonies)
                if (t.Incriminating) score += t.Credibility / 7f;

            bool admissible = inv.LawyerPresent;
            if (admissible)
            {
                score += inv.Contradictions * 7;
                if (inv.VoluntaryStatement) score += 25;
            }
            else score -= 10;

            inv.LegalScore = World.Clamp((int)score);
            string verdict = inv.LegalScore >= 65 ? "Sübut bazası güclüdür, ittiham irəli sürmək üçün kifayətdir."
                : inv.LegalScore >= 40 ? "Sübutlar qismən kifayətdir, məhkəmədə nəticə qeyri-müəyyəndir."
                : "Sübutlar kifayət deyil. İşin məhkəməyə göndərilməsi əsassız ittiham riski yaradır.";
            inv.LegalAssessmentText =
                "Təsdiqlənmiş sübut: " + verified + ", etibarsız: " + unreliable +
                ", ittihamedici ifadə: " + inv.Testimonies.FindAll(x => x.Incriminating).Count +
                ", ziddiyyət: " + inv.Contradictions +
                (inv.VoluntaryStatement ? ", könüllü ifadə var" : "") +
                (admissible ? "" : ". Vəkil iştirak etmədiyi üçün dindirmə materialları sübut kimi qəbul edilmir") +
                ". " + verdict;
            _w.Record("investigation_assess", inv.Id, null, inv.LegalScore);
            return inv.LegalScore;
        }

        // -------------------------------------------------------- 7-8. Yekun

        public CourtCase SendToCourt(Investigation inv)
        {
            if (inv.Stage < InvestigationStage.Conclusion || inv.Outcome != InvestigationOutcome.Open) return null;
            inv.Outcome = InvestigationOutcome.SentToCourt;
            inv.Stage = InvestigationStage.Finished;
            inv.ClosedDay = _w.State.Day;
            var c = new CourtSystem(_w).File(inv);
            inv.CourtCaseId = c.Id;
            _w.Log(LogCategory.Investigation, "İş məhkəməyə göndərildi", _w.NameOf(inv.SuspectId) + " — " + Loc.Name(inv.Type) + " (hüquqi bal: " + inv.LegalScore + ")");
            _w.Record("investigation_court", inv.Id);
            return c;
        }

        public void Close(Investigation inv, string reason)
        {
            if (inv.Outcome != InvestigationOutcome.Open) return;
            inv.Outcome = InvestigationOutcome.Closed;
            inv.Stage = InvestigationStage.Finished;
            inv.ClosedDay = _w.State.Day;
            var s = _w.Person(inv.SuspectId);
            if (s != null)
            {
                if (s.Status == PersonStatus.Detained)
                {
                    new SecuritySystem(_w).Release(s, "istintaq xitam verildi");
                    if (!inv.SuspectActuallyGuilty)
                    {
                        // Günahsız şəxsin saxlanılması institutlara zərər vurur
                        _w.ApplyPlayer(Indicator.InstitutionPrestige, -2);
                        _w.ApplyPlayer(Indicator.ArmyTrust, s.Category == PersonCategory.Military ? -2 : 0);
                    }
                }
                if (s.Status == PersonStatus.UnderInvestigation) s.Status = PersonStatus.Active;
                s.Suspicion = World.Clamp(s.Suspicion - 15);
                _w.AddService(s, "İstintaq bağlanıb: " + reason);
            }
            _w.Log(LogCategory.Investigation, "İstintaq bağlandı", _w.NameOf(inv.SuspectId) + " — " + reason);
            _w.Record("investigation_close", inv.Id, reason);
        }

        public List<Investigation> Active()
        {
            return _w.State.Investigations.FindAll(i => i.Outcome == InvestigationOutcome.Open);
        }
    }
}
