using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// İnteraktiv dindirmə: oyunçu sual seçir, sübut təqdim edir, cavabları müqayisə edir.
    /// Şübhəli susmaq və vəkil hüququna malikdir; ifadələr yalnız könüllü ola bilər.
    /// </summary>
    public class InterrogationSystem
    {
        readonly World _w;
        public InterrogationSystem(World w) { _w = w; }

        public const int MaxQuestions = 12;

        public static EvidenceTopic TopicOf(QuestionType q)
        {
            switch (q)
            {
                case QuestionType.Alibi: return EvidenceTopic.Meetings;
                case QuestionType.Finances: return EvidenceTopic.Finances;
                case QuestionType.Communications: return EvidenceTopic.Communications;
                case QuestionType.Meetings: return EvidenceTopic.Meetings;
                case QuestionType.Documents: return EvidenceTopic.Documents;
                case QuestionType.Orders: return EvidenceTopic.Orders;
            }
            return EvidenceTopic.Documents;
        }

        public bool CanAsk(Investigation inv, out string reason)
        {
            reason = null;
            if (inv.Stage != InvestigationStage.Interrogation) { reason = "Dindirmə mərhələsi deyil."; return false; }
            if (inv.Transcript.Count >= MaxQuestions) { reason = "Dindirmənin qanuni müddəti bitib."; return false; }
            return true;
        }

        bool Hides(Investigation inv, EvidenceTopic topic)
        {
            if (!inv.SuspectActuallyGuilty) return false;
            return Array.IndexOf(InvestigationSystem.RelevantTopics(inv.Type), topic) >= 0;
        }

        Claim ClaimFor(Investigation inv, EvidenceTopic topic)
        {
            foreach (var c in inv.Claims) if (c.Topic == topic) return c;
            return null;
        }

        public InterrogationLine Ask(Investigation inv, QuestionType q, string evidenceId = null)
        {
            string reason;
            if (!CanAsk(inv, out reason)) return null;
            var s = _w.Person(inv.SuspectId);
            if (s == null) return null;
            inv.LawyerPresent = s.LawyerAccess;

            var line = new InterrogationLine { Question = q, QuestionText = Loc.Name(q), EvidenceId = evidenceId };

            if (inv.SuspectSilent && q != QuestionType.OfferCooperation)
            {
                line.Answer = "Vəkilimin məsləhəti ilə ifadə verməkdən imtina edirəm. Bu, mənim qanuni hüququmdur.";
                inv.Transcript.Add(line);
                return line;
            }

            switch (q)
            {
                case QuestionType.PresentEvidence: AnswerEvidence(inv, s, line, evidenceId); break;
                case QuestionType.OfferCooperation: AnswerCooperation(inv, s, line); break;
                case QuestionType.DirectAccusation: AnswerAccusation(inv, s, line); break;
                default: AnswerTopic(inv, s, line, TopicOf(q)); break;
            }

            inv.Transcript.Add(line);
            _w.Record("interrogation", inv.Id, q.ToString());
            return line;
        }

        void AnswerTopic(Investigation inv, Person s, InterrogationLine line, EvidenceTopic topic)
        {
            var prior = ClaimFor(inv, topic);
            bool hides = Hides(inv, topic);

            if (prior != null)
            {
                // Təkrar sual: yalan danışan şəxs özünə zidd düşə bilər
                if (!prior.Truthful && _w.Rng.Chance((100 - s.Discipline) / 180.0 + inv.Contradictions * 0.05))
                {
                    line.Answer = Inconsistent(topic);
                    line.Contradiction = true;
                    inv.Contradictions++;
                }
                else line.Answer = "Bu barədə artıq izahat vermişəm: " + prior.Text;
                return;
            }

            bool truthful = !hides || _w.Rng.Chance(0.12 + (inv.Contradictions * 0.08));
            string text = truthful ? (hides ? PartialAdmission(topic) : Honest(topic)) : Denial(topic);
            inv.Claims.Add(new Claim { Topic = topic, Truthful = truthful, Text = text });
            line.Answer = text;
        }

        void AnswerEvidence(Investigation inv, Person s, InterrogationLine line, string evidenceId)
        {
            var e = inv.Evidence.Find(x => x.Id == evidenceId);
            if (e == null) { line.Answer = "Mənə nə göstərdiyinizi başa düşmürəm."; return; }
            line.QuestionText = "Sübut təqdim edildi: " + e.Description;
            e.PresentedInInterrogation = true;

            if (e.State == EvidenceState.Unreliable)
            {
                line.Answer = "Bu materialın mənşəyi məlum deyil. Vəkilim onun etibarsızlığını məhkəmədə sübut edəcək.";
                return;
            }
            if (!e.PointsToGuilt)
            {
                line.Answer = "Bunun izahı sadədir və sənədlərlə təsdiq oluna bilər. " + Honest(e.Topic);
                return;
            }
            var claim = ClaimFor(inv, e.Topic);
            if (claim != null && !claim.Truthful)
            {
                line.Contradiction = true;
                inv.Contradictions++;
                line.Answer = "...Bəlkə də bu məsələdə dəqiq ifadə verməmişəm. Detalları vəkillə müzakirə etməliyəm.";
                claim.Truthful = true;
                claim.Text = PartialAdmission(e.Topic);
            }
            else if (claim == null)
            {
                inv.Claims.Add(new Claim { Topic = e.Topic, Truthful = true, Text = PartialAdmission(e.Topic) });
                line.Answer = "Bu fakt mövcuddur, lakin onun qanunsuz olduğunu qəbul etmirəm.";
            }
            else line.Answer = "Bu barədə artıq məlumat vermişəm, yeni heç nə yoxdur.";

            // Güclü təzyiq altında şəxs susmaq hüququndan istifadə edə bilər
            if (inv.LawyerPresent && inv.Contradictions >= 2 && _w.Rng.Chance(s.Discipline / 300.0))
            {
                inv.SuspectSilent = true;
                line.Answer += " Bundan sonra yalnız vəkilin iştirakı ilə yazılı izahat verəcəyəm.";
            }
        }

        void AnswerCooperation(Investigation inv, Person s, InterrogationLine line)
        {
            if (!inv.SuspectActuallyGuilty)
            {
                line.Answer = "Mən istintaqla tam əməkdaşlıq edirəm. Gizlədəcəyim heç nə yoxdur.";
                return;
            }
            if (inv.VoluntaryStatement)
            {
                line.Answer = "İfadəmi artıq vermişəm və onu təsdiq edirəm.";
                return;
            }
            double p = 0.08 + inv.Contradictions * 0.17 + (100 - s.Loyalty) / 1000.0 - s.Ambition / 800.0;
            if (inv.LawyerPresent) p += 0.08; // Vəkil yüngülləşdirici halları izah edir
            if (_w.Rng.Chance(p))
            {
                inv.VoluntaryStatement = true;
                inv.SuspectSilent = false;
                line.Answer = VoluntaryText(inv.Type);
                if (inv.Type == CaseType.CoupConspiracy && !string.IsNullOrEmpty(s.PlotId))
                {
                    var plot = _w.Plot(s.PlotId);
                    if (plot != null)
                    {
                        plot.Secrecy = 0;
                        foreach (var id in plot.MemberIds)
                        {
                            var m = _w.Person(id);
                            if (m != null && m != s) new SecuritySystem(_w).Report(m, CaseType.CoupConspiracy, 70, "Şübhəlinin könüllü ifadəsində adı çəkilib.");
                        }
                        var leader = _w.Person(plot.LeaderId);
                        if (leader != null && leader != s) new SecuritySystem(_w).Report(leader, CaseType.CoupConspiracy, 85, "Könüllü ifadədə sui-qəsdin təşkilatçısı kimi göstərilib.");
                    }
                }
            }
            else line.Answer = "Əməkdaşlıq təklifinizi başa düşürəm, amma əlavə deyəcəyim bir şey yoxdur.";
        }

        void AnswerAccusation(Investigation inv, Person s, InterrogationLine line)
        {
            if (!inv.SuspectActuallyGuilty)
            {
                s.Loyalty = World.Clamp(s.Loyalty - 3);
                line.Answer = "Bu ittiham tamamilə əsassızdır. Dövlətə illərlə xidmət etmişəm və şikayət verəcəyəm.";
                return;
            }
            if (inv.Contradictions >= 3 && _w.Rng.Chance(0.35))
            {
                inv.VoluntaryStatement = true;
                line.Answer = VoluntaryText(inv.Type);
                return;
            }
            if (_w.Rng.Chance(0.25 + s.Discipline / 400.0))
            {
                inv.SuspectSilent = true;
                line.Answer = "Bu suala vəkilim olmadan cavab verməyəcəyəm. Susmaq hüququmdan istifadə edirəm.";
                return;
            }
            line.Answer = "Mən heç bir qanunsuz əməldə iştirak etməmişəm. Sübutlarınız əsassızdır.";
        }

        static string Denial(EvidenceTopic t)
        {
            switch (t)
            {
                case EvidenceTopic.Finances: return "Bütün gəlirlərim rəsmi maaşdan ibarətdir, başqa vəsaitim yoxdur.";
                case EvidenceTopic.Communications: return "Yalnız xidməti kanallardan istifadə edirəm, şəxsi yazışmalarım yoxdur.";
                case EvidenceTopic.Meetings: return "Son aylarda heç bir qeyri-rəsmi görüşdə olmamışam, axşamlar evdə idim.";
                case EvidenceTopic.Documents: return "Məxfi sənədlərə yalnız qaydaya uyğun və xidməti zərurətlə müraciət etmişəm.";
                case EvidenceTopic.Orders: return "Bütün əmrlərim qərargahla razılaşdırılıb, heç bir kənarlaşma olmayıb.";
            }
            return "Bu barədə heç nə bilmirəm.";
        }

        static string Honest(EvidenceTopic t)
        {
            switch (t)
            {
                case EvidenceTopic.Finances: return "Maaşım və həyat yoldaşımın gəlirləri bəyannamədə göstərilib, sənədləri təqdim edə bilərəm.";
                case EvidenceTopic.Communications: return "Xidməti telefon və rəsmi poçtdan istifadə edirəm, jurnallar açıqdır.";
                case EvidenceTopic.Meetings: return "Görüşlərim iş qrafikində qeyd olunub, köməkçim təsdiq edə bilər.";
                case EvidenceTopic.Documents: return "Sənədlərə müraciətlərim qeydiyyat jurnalındadır, hər biri əsaslandırılıb.";
                case EvidenceTopic.Orders: return "Əmrlərim yazılı formadadır və arxivdə saxlanılır.";
            }
            return "Hər şey qeydə alınıb.";
        }

        static string PartialAdmission(EvidenceTopic t)
        {
            switch (t)
            {
                case EvidenceTopic.Finances: return "Bəzi vəsaitlər qohumlarımın adınadır, bunu bəyan etməmişəm.";
                case EvidenceTopic.Communications: return "Bəli, bəzi həmkarlarla şəxsi kanallarla yazışmışam.";
                case EvidenceTopic.Meetings: return "Bir neçə qeyri-rəsmi görüş olub, lakin onlar siyasi xarakter daşımırdı.";
                case EvidenceTopic.Documents: return "Bəzi sənədləri evdə işləmək üçün götürmüşəm, bu səhv idi.";
                case EvidenceTopic.Orders: return "Bəzi əmrləri qərargahla razılaşdırmadan vermişəm.";
            }
            return "Qismən razıyam.";
        }

        static string Inconsistent(EvidenceTopic t)
        {
            switch (t)
            {
                case EvidenceTopic.Finances: return "Ola bilsin, bir dəfə kiçik məbləğdə borc götürmüşəm... dəqiq xatırlamıram.";
                case EvidenceTopic.Communications: return "Bəzən şəxsi telefondan da zəng etmişəm, amma bu vacib deyil.";
                case EvidenceTopic.Meetings: return "Bir axşam köhnə dostlarla görüşmüşdük... Bu, sadəcə şam yeməyi idi.";
                case EvidenceTopic.Documents: return "Bir-iki sənədi kabinetdən çıxarmış ola bilərəm, xatırlamıram.";
                case EvidenceTopic.Orders: return "Bəzi tapşırıqları şifahi vermişəm, yazılı sənəd olmaya bilər.";
            }
            return "Dəqiq xatırlamıram.";
        }

        static string VoluntaryText(CaseType t)
        {
            switch (t)
            {
                case CaseType.CoupConspiracy: return "Könüllü ifadə: Bir qrup zabitlə hökumətin dəyişdirilməsini müzakirə etdiyimizi etiraf edirəm. Adları istintaqa yazılı təqdim edəcəyəm.";
                case CaseType.Corruption: return "Könüllü ifadə: Podratçılardan qanunsuz vəsait aldığımı etiraf edirəm və ziyanı ödəməyə hazıram.";
                case CaseType.BudgetViolation: return "Könüllü ifadə: Satınalma qiymətlərinin şişirdilməsindən xəbərim olub və buna razılıq vermişəm.";
                case CaseType.InformationLeak: return "Könüllü ifadə: Məxfi sənədləri icazəsiz şəxslərə ötürdüyümü etiraf edirəm.";
                case CaseType.AbuseOfOffice: return "Könüllü ifadə: Səlahiyyətlərimi aşdığımı və tabeçiliyimdəkilərə qanunsuz göstərişlər verdiyimi etiraf edirəm.";
                case CaseType.Insubordination: return "Könüllü ifadə: Əmrləri bilərəkdən icra etmədiyimi etiraf edirəm.";
            }
            return "Könüllü ifadə verirəm.";
        }

        /// <summary>Cavabların müqayisəsi: hər mövzu üzrə iddia və ziddiyyət vəziyyəti.</summary>
        public List<string> CompareAnswers(Investigation inv)
        {
            var r = new List<string>();
            foreach (var c in inv.Claims)
            {
                bool contradicted = false;
                foreach (var e in inv.Evidence)
                    if (e.Topic == c.Topic && e.State == EvidenceState.Verified && e.PointsToGuilt && e.PresentedInInterrogation) contradicted = true;
                foreach (var l in inv.Transcript)
                    if (l.Contradiction && (l.Question == QuestionType.PresentEvidence || TopicOf(l.Question) == c.Topic)) contradicted = true;
                r.Add(Loc.Name(c.Topic) + ": «" + c.Text + "»" + (contradicted ? "  — ZİDDİYYƏT AŞKARLANIB" : ""));
            }
            return r;
        }
    }
}
