using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Systems;

namespace WorldDominion.Runtime.UI
{
    public partial class GameView
    {
        // ================================================================ İstintaqlar siyahısı

        void BuildInvestigations()
        {
            var active = _s.Investigations.Active();
            var card = Card("Aktiv istintaqlar");
            if (active.Count == 0) UIKit.Label(card, "Aktiv istintaq yoxdur. İstintaqı kəşfiyyat hesabatından, hadisədən və ya şəxsi dosyedən başlada bilərsiniz.", Theme.FontSmall + 1, Theme.Muted);
            foreach (var inv in active) InvestigationRow(card, inv);

            var done = Card("Bitmiş istintaqlar");
            int n = 0;
            for (int i = _s.State.Investigations.Count - 1; i >= 0 && n < 25; i--)
            {
                var inv = _s.State.Investigations[i];
                if (inv.Outcome == InvestigationOutcome.Open) continue;
                InvestigationRow(done, inv);
                n++;
            }
            if (n == 0) UIKit.Label(done, "Yoxdur.", Theme.FontSmall + 1, Theme.Muted);
        }

        void InvestigationRow(Transform parent, Investigation inv)
        {
            var p = W.Person(inv.SuspectId);
            if (p == null) return;
            var i2 = inv;
            string status = inv.Outcome == InvestigationOutcome.Open ? Loc.Name(inv.Stage)
                : inv.Outcome == InvestigationOutcome.SentToCourt ? "Məhkəməyə göndərilib" : "Bağlanıb";
            PersonRow(parent, p, Loc.Name(inv.Type) + " · " + status, () => OpenInvestigation(i2));
        }

        void OpenInvestigation(Investigation inv)
        {
            if (inv == null) return;
            if (_detail == null && _tab != Tab.Investigations) { _tab = Tab.Investigations; BuildTabs(); }
            OpenDetail(() => BuildInvestigationDetail(inv));
        }

        // ================================================================ İstintaq işi

        void BuildInvestigationDetail(Investigation inv)
        {
            BackButton();
            var p = W.Person(inv.SuspectId);
            var head = Card("İstintaq işi № " + inv.Id);
            if (p != null) PersonRow(head, p, "Şübhəli", () => OpenDossier(p));
            Field(head, "Maddə", Loc.Name(inv.Type));
            Field(head, "Başlanıb", Loc.Date(inv.OpenedDay));
            Field(head, "Mənbə", inv.Source);
            Field(head, "Vəkil", p != null && p.LawyerAccess ? "İştirak edir" : "Məhdudlaşdırılıb", p != null && p.LawyerAccess ? Theme.Green : Theme.Red);

            // Mərhələlər
            var stages = Card("Mərhələlər");
            for (int i = 0; i <= (int)InvestigationStage.Finished; i++)
            {
                var st = (InvestigationStage)i;
                Color c = (int)inv.Stage > i ? Theme.Green : inv.Stage == st ? Theme.Gold : Theme.Muted;
                string mark = (int)inv.Stage > i ? "[+] " : inv.Stage == st ? "[>] " : "[ ] ";
                UIKit.Label(stages, UIKit.Colorize(mark + Loc.Name(st), c), Theme.FontSmall + 2, Theme.Text, inv.Stage == st ? FontStyle.Bold : FontStyle.Normal);
            }

            if (inv.Outcome == InvestigationOutcome.Open) BuildStagePanel(inv, p);
            else
            {
                var res = Card("Nəticə");
                UIKit.Label(res, inv.Outcome == InvestigationOutcome.SentToCourt ? "İş məhkəməyə göndərilib." : "İstintaq bağlanıb.", Theme.FontBody);
                if (inv.LegalScore >= 0) Meter(res, "Hüquqi bal", inv.LegalScore);
                if (!string.IsNullOrEmpty(inv.LegalAssessmentText)) UIKit.Label(res, inv.LegalAssessmentText, Theme.FontSmall + 1, Theme.Muted);
                if (!string.IsNullOrEmpty(inv.CourtCaseId))
                {
                    var cc = W.Court(inv.CourtCaseId);
                    if (cc != null) UIKit.Label(res, Loc.Name(cc.Court) + ": " + Loc.Name(cc.Verdict) + (cc.Sanction != Sanction.None ? " · " + Loc.Name(cc.Sanction) : ""), Theme.FontBody, Theme.Gold);
                    UIKit.Button(res, "Məhkəmə bölməsi", () => SelectTab(Tab.Court), Theme.PanelHi, Theme.FontSmall + 2, 80);
                }
            }

            EvidenceCard(inv);
            if (inv.Testimonies.Count > 0)
            {
                var t = Card("Şahid ifadələri");
                foreach (var tm in inv.Testimonies)
                    UIKit.Label(t, "<b>" + W.TitleOf(W.Person(tm.WitnessId)) + "</b> " + UIKit.Colorize("(etibarlılıq " + tm.Credibility + ")", Theme.Muted) +
                        "\n«" + tm.Text + "»" + (tm.Incriminating ? UIKit.Colorize("  — ittihamedici", Theme.Red) : ""), Theme.FontSmall + 1);
            }
            if (inv.Transcript.Count > 0 && inv.Stage != InvestigationStage.Interrogation)
            {
                var t = Card("Dindirmə protokolu (" + inv.Transcript.Count + " sual)");
                UIKit.Button(t, "Protokola bax", () => OpenDetail(() => BuildInterrogation(inv)), Theme.PanelHi, Theme.FontSmall + 2, 80);
            }
        }

        void EvidenceCard(Investigation inv)
        {
            if (inv.Evidence.Count == 0) return;
            var card = Card("Sübutlar");
            foreach (var e in inv.Evidence)
            {
                var ev = e;
                var box = UIKit.VList(card, 6, 14, Theme.PanelAlt, "Evidence");
                Color sc = e.State == EvidenceState.Verified ? Theme.Green : e.State == EvidenceState.Unreliable ? Theme.Red : Theme.Muted;
                UIKit.Label(box.transform, UIKit.Colorize(Loc.Name(e.Topic) + " · " + Loc.Name(e.State), sc) + "\n" + e.Description, Theme.FontSmall + 1);
                if (inv.Stage == InvestigationStage.EvidenceReview && e.State == EvidenceState.Unchecked && inv.Outcome == InvestigationOutcome.Open)
                    UIKit.Button(box.transform, "Ekspertizaya göndər", () => { _s.Investigations.VerifyEvidence(inv, ev.Id); _s.World.SyncRng(); Changed(); }, Theme.BlueDark, Theme.FontSmall + 2, 76);
            }
        }

        void AdvanceButton(Transform parent, Investigation inv, string label)
        {
            UIKit.Button(parent, label, () =>
            {
                string reason;
                if (!_s.Investigations.CanAdvance(inv, out reason)) { _app.Modals.Toast(reason); return; }
                _s.Investigations.Advance(inv);
                Changed();
            }, Theme.GoldDark, Theme.FontBody, 90);
        }

        void BuildStagePanel(Investigation inv, Person p)
        {
            var card = Card("Cari mərhələ: " + Loc.Name(inv.Stage), Theme.Blue);
            switch (inv.Stage)
            {
                case InvestigationStage.Report:
                    UIKit.Label(card, "Şübhə barədə məlumat qeydə alınıb. İlkin araşdırma başlamazdan əvvəl şəxsin hüquqları və vəzifəsi saxlanılır.", Theme.FontSmall + 1, Theme.Muted);
                    AdvanceButton(card, inv, "İlkin araşdırmaya başla");
                    break;
                case InvestigationStage.Preliminary:
                    if (inv.Evidence.Count == 0)
                    {
                        UIKit.Label(card, "Təhlükəsizlik qurumu sənədləri, maliyyə məlumatlarını və yazışmaları qanuni qaydada toplayacaq.", Theme.FontSmall + 1, Theme.Muted);
                        UIKit.Button(card, "Material topla", () => { _s.Investigations.GatherEvidence(inv); _s.World.SyncRng(); Changed(); }, Theme.BlueDark, Theme.FontBody, 90);
                    }
                    else AdvanceButton(card, inv, "Sübutların yoxlanılmasına keç");
                    break;
                case InvestigationStage.EvidenceReview:
                    UIKit.Label(card, "Hər bir materialı ekspertizaya göndərin. Etibarsız sübutlar ittihamı zəiflədir.", Theme.FontSmall + 1, Theme.Muted);
                    AdvanceButton(card, inv, "Şahid ifadələrinə keç");
                    break;
                case InvestigationStage.Witnesses:
                    UIKit.Label(card, "Ən çoxu " + InvestigationSystem.MaxTestimonies + " şahid dindirilə bilər. Şahidin şübhəli ilə münasibəti ifadəsinin etibarlılığına təsir edir.", Theme.FontSmall + 1, Theme.Muted);
                    if (inv.Testimonies.Count < InvestigationSystem.MaxTestimonies)
                    {
                        foreach (var w in _s.Investigations.WitnessCandidates(inv))
                        {
                            var witness = w;
                            int rel = p != null ? w.GetRelation(p.Id) : 0;
                            string relText = rel >= 40 ? "yaxın əlaqə" : rel <= -40 ? "düşmən münasibət" : "həmkar";
                            UIKit.Button(card, "İfadə al: " + W.TitleOf(w) + " (" + relText + ")", () =>
                            {
                                _s.Investigations.TakeTestimony(inv, witness.Id);
                                _s.World.SyncRng();
                                Changed();
                            }, Theme.PanelAlt, Theme.FontSmall + 1, 80);
                        }
                    }
                    AdvanceButton(card, inv, "Dindirməyə keç");
                    break;
                case InvestigationStage.Interrogation:
                    UIKit.Label(card, "Dindirmə yalnız qanuni prosedurla, vəkilin iştirakı ilə aparılır. Şübhəli susmaq hüququna malikdir.", Theme.FontSmall + 1, Theme.Muted);
                    UIKit.Button(card, "Dindirmə otağı (" + inv.Transcript.Count + "/" + InterrogationSystem.MaxQuestions + ")",
                        () => OpenDetail(() => BuildInterrogation(inv)), Theme.BlueDark, Theme.FontBody, 90);
                    AdvanceButton(card, inv, "Hüquqi qiymətləndirməyə keç");
                    break;
                case InvestigationStage.LegalAssessment:
                    if (inv.LegalScore < 0)
                        UIKit.Button(card, "Hüquqi qiymətləndirmə apar", () => { _s.Investigations.Assess(inv); Changed(); }, Theme.BlueDark, Theme.FontBody, 90);
                    else
                    {
                        Meter(card, "Hüquqi bal", inv.LegalScore);
                        UIKit.Label(card, inv.LegalAssessmentText, Theme.FontSmall + 1);
                        AdvanceButton(card, inv, "Yekunlaşdırmaya keç");
                    }
                    break;
                case InvestigationStage.Conclusion:
                    Meter(card, "Hüquqi bal", Math.Max(0, inv.LegalScore));
                    UIKit.Label(card, inv.LegalAssessmentText ?? "", Theme.FontSmall + 1, Theme.Muted);
                    if (inv.LegalScore < 40)
                        UIKit.Label(card, UIKit.Colorize("Xəbərdarlıq: zəif sübutlarla məhkəməyə müraciət əsassız ittiham riski yaradır və bəraət halında ordunun etimadına zərər vurur.", Theme.Red), Theme.FontSmall + 1);
                    var row = ButtonRow(card);
                    Btn(row, "Məhkəməyə göndər", () =>
                    {
                        var cc = _s.SendToCourt(inv);
                        if (cc != null) _app.Modals.Toast(Loc.Name(cc.Court) + ": iclas " + Loc.Date(cc.HearingDay));
                        Changed();
                    }, Theme.GoldDark);
                    Btn(row, "İşi bağla", () => { _s.CloseInvestigation(inv, "sübut kifayət etmədi"); Changed(); }, Theme.PanelHi);
                    break;
            }

            if (inv.Stage >= InvestigationStage.Preliminary && p != null && p.Status != PersonStatus.Detained)
            {
                UIKit.Button(card, "Şübhəlini saxla (qanuni əsasla)", () => _app.Modals.Confirm(
                    "Saxlanılma " + SecuritySystem.MaxDetentionDays + " gündən artıq ola bilməz. Yüksək vəzifəli şəxsin saxlanılması hərbi rəhbərliyin münasibətinə təsir edə bilər. Davam edilsin?",
                    "Saxla", () =>
                    {
                        string err = _s.Security.Detain(p);
                        if (err != null) _app.Modals.Toast(err);
                        Changed();
                    }), Theme.RedDark, Theme.FontSmall + 2, 80);
            }
            if (inv.Stage < InvestigationStage.Conclusion)
                UIKit.Button(card, "İstintaqa xitam ver", () => _app.Modals.Confirm("İstintaq bağlansın? Şəxs saxlanılıbsa azad ediləcək.", "Bağla", () =>
                {
                    _s.CloseInvestigation(inv, "istintaqa xitam verildi");
                    Changed();
                }), Theme.PanelHi, Theme.FontSmall + 2, 80);
        }

        // ================================================================ Dindirmə otağı

        static readonly QuestionType[] TopicQuestions =
        {
            QuestionType.Alibi, QuestionType.Finances, QuestionType.Communications,
            QuestionType.Meetings, QuestionType.Documents, QuestionType.Orders
        };

        void BuildInterrogation(Investigation inv)
        {
            BackButton();
            var p = W.Person(inv.SuspectId);
            var head = UIKit.HRow(_content, 20, 20, Theme.Panel, "Room");
            var img = UIKit.Rect("Portrait", head.transform).gameObject.AddComponent<RawImage>();
            if (p != null) img.texture = PortraitFactory.Get(p);
            UIKit.Layout(img, 150, 150, 0, -1, 150, 150);
            var info = UIKit.VList(head.transform, 6, 0);
            UIKit.Layout(info, -1, -1, 1);
            UIKit.Label(info.transform, "<b>Dindirmə otağı</b>", Theme.FontHeader, Theme.Gold);
            UIKit.Label(info.transform, (p != null ? W.TitleOf(p) : "") + "\n" + Loc.Name(inv.Type), Theme.FontSmall + 1);
            UIKit.Label(info.transform, (inv.LawyerPresent ? UIKit.Colorize("Vəkil iştirak edir", Theme.Green) : UIKit.Colorize("Vəkil yoxdur — ifadələr sübut kimi qəbul edilməyəcək", Theme.Red)) +
                "\nZiddiyyətlər: " + inv.Contradictions + (inv.VoluntaryStatement ? UIKit.Colorize(" · könüllü ifadə alınıb", Theme.Gold) : "") +
                (inv.SuspectSilent ? UIKit.Colorize(" · susmaq hüququndan istifadə edir", Theme.Muted) : ""), Theme.FontSmall);

            var log = Card("Protokol");
            if (inv.Transcript.Count == 0) UIKit.Label(log, "Sual verilməyib.", Theme.FontSmall + 1, Theme.Muted);
            foreach (var l in inv.Transcript)
            {
                var q = UIKit.VList(log, 4, 14, Theme.BlueDark, "Q");
                UIKit.Label(q.transform, "<b>Müstəntiq:</b> " + l.QuestionText, Theme.FontSmall + 1);
                var a = UIKit.VList(log, 4, 14, l.Contradiction ? Theme.RedDark : Theme.PanelAlt, "A");
                UIKit.Label(a.transform, "<b>" + (p != null ? p.LastName : "Şübhəli") + ":</b> " + l.Answer +
                    (l.Contradiction ? UIKit.Colorize("\nZİDDİYYƏT QEYDƏ ALINDI", Theme.Gold) : ""), Theme.FontSmall + 1);
            }

            var cmp = _s.Interrogation.CompareAnswers(inv);
            if (cmp.Count > 0)
            {
                var c = Card("Cavabların müqayisəsi");
                foreach (var line in cmp) UIKit.Label(c, "• " + line, Theme.FontSmall + 1);
            }

            string reason;
            if (!_s.Interrogation.CanAsk(inv, out reason))
            {
                UIKit.Label(_content, reason, Theme.FontSmall + 1, Theme.Muted);
                return;
            }
            var qs = Card("Sual seçin (" + inv.Transcript.Count + "/" + InterrogationSystem.MaxQuestions + ")", Theme.Blue);
            foreach (var qt in TopicQuestions)
            {
                var qq = qt;
                UIKit.Button(qs, Loc.Name(qt), () => Ask(inv, qq, null), Theme.PanelAlt, Theme.FontSmall + 1, 80);
            }
            var row = ButtonRow(qs);
            Btn(row, "Sübut təqdim et", () =>
            {
                var usable = inv.Evidence.FindAll(e => e.State != EvidenceState.Unchecked);
                if (usable.Count == 0) { _app.Modals.Toast("Yoxlanılmış sübut yoxdur."); return; }
                var labels = new List<string>();
                var hints = new List<string>();
                foreach (var e in usable) { labels.Add(e.Description); hints.Add(Loc.Name(e.Topic) + " · " + Loc.Name(e.State) + (e.PresentedInInterrogation ? " · artıq təqdim olunub" : "")); }
                _app.Modals.Choose("Hansı sübut təqdim edilsin?", labels, i => Ask(inv, QuestionType.PresentEvidence, usable[i].Id), hints);
            }, Theme.BlueDark);
            var row2 = ButtonRow(qs);
            Btn(row2, "Könüllü ifadə imkanı", () => Ask(inv, QuestionType.OfferCooperation, null), Theme.GreenDark);
            Btn(row2, "İttihamı bildir", () => Ask(inv, QuestionType.DirectAccusation, null), Theme.RedDark);
        }

        void Ask(Investigation inv, QuestionType q, string evidenceId)
        {
            _s.Interrogation.Ask(inv, q, evidenceId);
            _s.World.SyncRng();
            RenderContent(false);
            Canvas.ForceUpdateCanvases();
            _contentScroll.verticalNormalizedPosition = 0.35f;
        }

        // ================================================================ Məhkəmə

        void BuildCourt()
        {
            foreach (CourtType ct in new[] { CourtType.Military, CourtType.Civil })
            {
                var card = Card(Loc.Name(ct));
                int n = 0;
                for (int i = _s.State.CourtCases.Count - 1; i >= 0; i--)
                {
                    var c = _s.State.CourtCases[i];
                    if (c.Court != ct) continue;
                    if (++n > 25) break;
                    CourtCard(card, c);
                }
                if (n == 0) UIKit.Label(card, "İş yoxdur.", Theme.FontSmall + 1, Theme.Muted);
            }
        }

        void CourtCard(Transform parent, CourtCase c)
        {
            var p = W.Person(c.DefendantId);
            var box = UIKit.VList(parent, 8, 16, Theme.PanelAlt, "Case");
            if (p != null) PersonRow(box.transform, p, "Təqsirləndirilən", () => OpenDossier(p));
            Field(box.transform, "İttiham", Loc.Name(c.Charge));
            Field(box.transform, "Sübut balı", c.EvidenceScore.ToString());
            if (c.Verdict == Verdict.Pending)
            {
                Field(box.transform, "Məhkəmə iclası", Loc.Date(c.HearingDay), Theme.Gold);
                UIKit.Label(box.transform, "Məhkəmə müstəqildir və hökmü yalnız sübutlara əsasən çıxaracaq.", Theme.FontSmall, Theme.Muted);
                return;
            }
            Field(box.transform, "Hökm", Loc.Name(c.Verdict), c.Verdict == Verdict.Guilty ? Theme.Red : Theme.Green);
            if (!string.IsNullOrEmpty(c.Summary)) UIKit.Label(box.transform, c.Summary, Theme.FontSmall, Theme.Muted);
            if (c.Verdict == Verdict.Guilty)
            {
                if (c.Sanction == Sanction.None)
                {
                    int left = Math.Max(0, CourtSystem.SanctionDeadlineDays - (_s.State.Day - c.DecidedDay));
                    UIKit.Label(box.transform, UIKit.Colorize("Tədbir seçilməlidir (qalan müddət: " + left + " gün, əks halda vəzifədən azad ediləcək).", Theme.Gold), Theme.FontSmall + 1);
                    foreach (var sanction in _s.Courts.AvailableSanctions(c))
                    {
                        var sn = sanction;
                        var opt = UIKit.VList(box.transform, 4, 10, Theme.Panel, "Sanction");
                        UIKit.Button(opt.transform, Loc.Name(sanction), () =>
                        {
                            _s.Courts.ApplySanction(c, sn);
                            Changed();
                        }, sanction == Sanction.CourtSentence ? Theme.RedDark : Theme.BlueDark, Theme.FontSmall + 2, 76);
                        UIKit.Label(opt.transform, CourtSystem.SanctionHint(c.Charge, sanction), Theme.FontSmall - 1, Theme.Muted);
                    }
                }
                else Field(box.transform, "Tətbiq edilən tədbir", Loc.Name(c.Sanction), Theme.Gold);
            }
        }
    }
}
