using System;
using System.Collections.Generic;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Systems;

namespace WorldDominion.Android.UI
{
    public partial class GameScreen
    {
        // ================================================================ Şəxsi dosyelər

        int _dossierFilter;

        void BuildDossiers()
        {
            string[] names = { "Hamısı", "Hərbi", "Mülki", "Təhl.", "Arxiv" };
            var row = ButtonRow(_content);
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                _ui.Button(row, names[i], () => { _dossierFilter = idx; Render(true); }, _dossierFilter == idx ? Theme.GoldDark : Theme.Panel, 12.5f, 1, 40);
            }
            var list = new List<Person>();
            foreach (var p in _s.State.Persons)
            {
                bool service = p.IsInService || p.Status == PersonStatus.Detained;
                switch (_dossierFilter)
                {
                    case 0: if (!service) continue; break;
                    case 1: if (!service || p.Category != PersonCategory.Military) continue; break;
                    case 2: if (!service || p.Category != PersonCategory.Civil) continue; break;
                    case 3: if (!service || p.Category != PersonCategory.Security) continue; break;
                    case 4: if (service) continue; break;
                }
                list.Add(p);
            }
            list.Sort((a, b) =>
            {
                int w = PersonnelSystem.CommandWeight(b.Position).CompareTo(PersonnelSystem.CommandWeight(a.Position));
                return w != 0 ? w : ((int)b.Rank).CompareTo((int)a.Rank);
            });
            _ui.Text(_content, list.Count + " şəxs", 12.5f, Theme.Muted);
            foreach (var p in list)
            {
                var person = p;
                PersonRow(_content, p, Loc.Name(p.Category) + " · yaş " + p.Age(W.Year) + " · etibarlılıq " + _s.Personnel.AssessedReliability(p), () => OpenDossier(person));
            }
        }

        void OpenDossier(Person p)
        {
            if (_tab != Tab.Dossiers && _detail == null) { _tab = Tab.Dossiers; BuildTabs(); }
            OpenDetail(() => BuildDossier(p));
        }

        void BuildDossier(Person p)
        {
            BackButton();
            var top = _ui.HBox(_content, 10);
            top.SetPadding(_ui.Dp(14), _ui.Dp(14), _ui.Dp(14), _ui.Dp(14));
            top.Background = _ui.Rounded(Theme.Panel);
            _ui.Image(top, Portraits.Get(p), 110);
            var info = new LinearLayout(_app) { Orientation = Orientation.Vertical };
            _ui.Add(top, info, 0, 1);
            _ui.Text(info, p.FullName, 20, Theme.Text, true);
            _ui.Text(info, Loc.Name(p.Rank), 15, Theme.Gold);
            _ui.Text(info, Loc.Name(p.Position), 13.5f, Theme.Muted);
            _ui.Label(info, Ui.C(Loc.Name(p.Status), p.IsInService && p.Status == PersonStatus.Active ? Theme.HexGreen : StatusHex(p.Status)), 13.5f, null, true);

            var data = Card("Şəxsi məlumatlar");
            Field(data, "Yaş", p.Age(W.Year).ToString());
            Field(data, "Vətəndaşlıq", p.Citizenship);
            Field(data, "Kateqoriya", Loc.Name(p.Category));
            Field(data, "Rütbə", Loc.Name(p.Rank));
            Field(data, "Vəzifə", Loc.Name(p.Position));
            Field(data, "Hazırkı status", Loc.Name(p.Status));
            Field(data, "İntizam vəziyyəti", _s.Personnel.DisciplineState(p));
            Meter(data, "Etibarlılıq göstəricisi (qiymətləndirmə)", _s.Personnel.AssessedReliability(p));
            Meter(data, "Təcrübə", p.Experience);
            Meter(data, "Liderlik", p.Leadership);
            Meter(data, "İntizam", p.Discipline);
            Field(data, "Sədaqət (təxmini)", EstimatedWord(p, p.Loyalty));
            Field(data, "Ambisiya (təxmini)", EstimatedWord(p, p.Ambition));
            Field(data, "Şübhə səviyyəsi", p.Suspicion + "/100", p.Suspicion > 40 ? Theme.Red : Theme.Text);

            if (p.IsInService) BuildDossierActions(p);
            else if (p.Status == PersonStatus.Detained)
            {
                var a = Card("Əməliyyatlar");
                var r = ButtonRow(a);
                var inv = _s.Investigations.ActiveFor(p);
                if (inv != null) Btn(r, "İstintaq işi", () => OpenInvestigation(inv));
                Btn(r, "Saxlanılanlar", () => SelectTab(Tab.Detained));
            }

            var service = Card("Xidmət tarixçəsi");
            var entries = new List<ServiceEntry>(p.Service);
            entries.Sort((a, b) => b.Day.CompareTo(a.Day));
            int shown = 0;
            foreach (var e in entries)
            {
                if (shown++ >= 25) break;
                _ui.Label(service, Ui.C(e.Day < 0 ? Loc.Year(e.Day).ToString() : Loc.Date(e.Day), Theme.HexMuted) + " &nbsp;" + Ui.Esc(e.Text), 13.5f);
            }

            var awards = Card("Mükafatlar");
            if (p.Awards.Count == 0) _ui.Text(awards, "Yoxdur", 13.5f, Theme.Muted);
            foreach (var a in p.Awards) _ui.Text(awards, "• " + a, 13.5f);

            var warns = Card("Xəbərdarlıqlar", Theme.Red);
            if (p.Warnings.Count == 0) _ui.Text(warns, "Yoxdur", 13.5f, Theme.Muted);
            foreach (var w in p.Warnings)
                _ui.Label(warns, Ui.C(w.Day < 0 ? "arxiv" : Loc.Date(w.Day), Theme.HexMuted) + " &nbsp;" + Ui.Esc(w.Text), 13.5f);

            var invs = Card("İstintaq tarixçəsi");
            if (p.InvestigationIds.Count == 0) _ui.Text(invs, "Barəsində istintaq aparılmayıb.", 13.5f, Theme.Muted);
            foreach (var id in p.InvestigationIds)
            {
                var inv = W.Investigation(id);
                if (inv == null) continue;
                var i2 = inv;
                string state = inv.Outcome == InvestigationOutcome.Open ? Loc.Name(inv.Stage)
                    : inv.Outcome == InvestigationOutcome.SentToCourt ? "Məhkəməyə göndərilib" : "Bağlanıb";
                _ui.Button(invs, Loc.Date(inv.OpenedDay) + " — " + Loc.Name(inv.Type) + " (" + state + ")", () => OpenInvestigation(i2), Theme.PanelAlt, 13);
            }

            var rels = Card("Əlaqəli şəxslər");
            var related = new List<Relation>(p.Relations);
            related.Sort((a, b) => Math.Abs(b.Value).CompareTo(Math.Abs(a.Value)));
            int rc = 0;
            foreach (var r in related)
            {
                if (Math.Abs(r.Value) < 20) continue;
                var o = W.Person(r.OtherId);
                if (o == null) continue;
                if (rc++ >= 10) break;
                string kind = r.Value >= 50 ? "yaxın müttəfiq" : r.Value >= 20 ? "dost münasibət" : r.Value <= -50 ? "kəskin rəqib" : "gərgin münasibət";
                var other = o;
                _ui.Button(rels, W.TitleOf(o) + " — " + kind, () => OpenDossier(other), r.Value >= 0 ? Theme.PanelAlt : Theme.RedDark, 13);
            }
            if (rc == 0) _ui.Text(rels, "Qeydə alınmış mühüm əlaqə yoxdur.", 13.5f, Theme.Muted);
        }

        static Position[] PositionsFor(PersonCategory c)
        {
            var list = new List<Position>();
            foreach (Position pos in Enum.GetValues(typeof(Position)))
            {
                if (pos == Position.None) continue;
                bool ok = c == PersonCategory.Military ? (PersonnelSystem.IsMilitaryPost(pos) || pos == Position.DefenseMinister)
                    : c == PersonCategory.Security ? PersonnelSystem.IsSecurityPost(pos) || pos == Position.InteriorMinister
                    : PersonnelSystem.IsCivilPost(pos);
                if (ok) list.Add(pos);
            }
            list.Add(Position.None);
            return list.ToArray();
        }

        void BuildDossierActions(Person p)
        {
            var card = Card("Prezidentin səlahiyyətləri");
            var r1 = ButtonRow(card);
            Btn(r1, "Vəzifəyə təyin et", () =>
            {
                var posList = PositionsFor(p.Category);
                var labels = new List<string>();
                var hints = new List<string>();
                foreach (var pos in posList)
                {
                    labels.Add(Loc.Name(pos));
                    var holder = W.Holder(pos);
                    bool multi = pos == Position.CorpsCommander || pos == Position.DivisionCommander || pos == Position.StaffOfficer || pos == Position.SecurityOfficer;
                    hints.Add(holder != null && holder != p && !multi ? "Hazırda: " + W.TitleOf(holder) + " (ehtiyata keçiriləcək)" : "");
                }
                Dlg.Choose("Yeni vəzifə: " + p.FullName, labels, i =>
                {
                    if (posList[i] == Position.SecurityChief) _s.Security.AppointHead(p);
                    else _s.Personnel.Appoint(p, posList[i]);
                    _app.Toast("Təyinat həyata keçirildi.");
                    Changed();
                }, hints);
            }, Theme.BlueDark);
            if (p.Category != PersonCategory.Civil)
            {
                var rr = ButtonRow(card);
                Btn(rr, "Rütbəni artır", () => { if (_s.Personnel.ChangeRank(p, 1)) Changed(); else _app.Toast("Ən yüksək rütbədir."); }, Theme.GreenDark);
                Btn(rr, "Rütbəni azalt", () => Dlg.Confirm("Rütbənin aşağı salınması şəxsin sədaqətini kəskin azaldacaq. Davam edilsin?", "Azalt",
                    () => { _s.Personnel.ChangeRank(p, -1); Changed(); }), Theme.RedDark);
            }

            var r2 = ButtonRow(card);
            Btn(r2, "Təltif et", () => Dlg.Choose("Təltif", PersonnelSystem.AwardNames, i => { _s.Personnel.Award(p, PersonnelSystem.AwardNames[i]); Changed(); }), Theme.GoldDark);
            Btn(r2, "Xəbərdarlıq", () =>
            {
                var reasons = new[] { "Xidməti vəzifələrə səhlənkar münasibət", "Subordinasiyanın pozulması", "Siyasi bəyanatlar", "Hesabatlılıq qaydalarının pozulması" };
                Dlg.Choose("Xəbərdarlığın səbəbi", reasons, i => { _s.Personnel.Warn(p, reasons[i]); Changed(); });
            });

            var r3 = ButtonRow(card);
            var active = _s.Investigations.ActiveFor(p);
            if (active == null)
                Btn(r3, "İstintaq başlat", () =>
                {
                    var types = (CaseType[])Enum.GetValues(typeof(CaseType));
                    var labels = new List<string>();
                    foreach (var t in types) labels.Add(Loc.Name(t));
                    Dlg.Choose("İstintaqın mövzusu", labels, i =>
                    {
                        var inv = _s.OpenInvestigation(p, types[i], "Prezidentin göstərişi");
                        Changed();
                        OpenInvestigation(inv);
                    });
                }, Theme.GoldDark);
            else Btn(r3, "İstintaq işi", () => OpenInvestigation(active), Theme.GoldDark);
            if (p.Category == PersonCategory.Security && _s.State.Agency.HeadId != p.Id)
                Btn(r3, "Qurumun rəhbəri et", () => { _s.Security.AppointHead(p); Changed(); }, Theme.BlueDark);

            var r4 = ButtonRow(card);
            Btn(r4, "Vəzifədən azad et", () =>
            {
                bool justified = p.Suspicion > 30 || p.Warnings.Count >= 2;
                Dlg.Confirm(justified
                        ? "Şəxs vəzifədən azad edilsin? Tərəfdarlarının sədaqəti azalacaq."
                        : "Bu şəxs barədə rəsmi əsas (xəbərdarlıq və ya hesabat) yoxdur. Əsassız azad etmə ordunun etimadını və institutların nüfuzunu azaldacaq. Davam edilsin?",
                    "Azad et", () => { _s.Personnel.Dismiss(p, justified, "Prezidentin fərmanı"); Changed(); });
            }, Theme.RedDark);
            Btn(r4, "Təqaüdə göndər", () => Dlg.Confirm(p.FullName + " təqaüdə göndərilsin?", "Təsdiq", () => { _s.Personnel.Retire(p, "Prezidentin fərmanı"); Changed(); }));
        }

        // ================================================================ İstintaqlar

        void BuildInvestigations()
        {
            var active = _s.Investigations.Active();
            var card = Card("Aktiv istintaqlar");
            if (active.Count == 0) _ui.Text(card, "Aktiv istintaq yoxdur. İstintaqı kəşfiyyat hesabatından, hadisədən və ya şəxsi dosyedən başlada bilərsiniz.", 13.5f, Theme.Muted);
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
            if (n == 0) _ui.Text(done, "Yoxdur.", 13.5f, Theme.Muted);
        }

        void InvestigationRow(LinearLayout parent, Investigation inv)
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

        void BuildInvestigationDetail(Investigation inv)
        {
            BackButton();
            var p = W.Person(inv.SuspectId);
            var head = Card("İstintaq işi № " + inv.Id);
            if (p != null) PersonRow(head, p, "Şübhəli", () => OpenDossier(p));
            Field(head, "Maddə", Loc.Name(inv.Type));
            Field(head, "Başlanıb", Loc.Date(inv.OpenedDay));
            Field(head, "Mənbə", inv.Source ?? "");
            bool lawyer = p != null && p.LawyerAccess;
            Field(head, "Vəkil", lawyer ? "İştirak edir" : "Məhdudlaşdırılıb", lawyer ? Theme.Green : Theme.Red);

            var stages = Card("Mərhələlər");
            for (int i = 0; i <= (int)InvestigationStage.Finished; i++)
            {
                var st = (InvestigationStage)i;
                string hex = (int)inv.Stage > i ? Theme.HexGreen : inv.Stage == st ? Theme.HexGold : Theme.HexMuted;
                string mark = (int)inv.Stage > i ? "[+] " : inv.Stage == st ? "[>] " : "[ ] ";
                _ui.Label(stages, Ui.C(mark + Loc.Name(st), hex), 14, null, inv.Stage == st);
            }

            if (inv.Outcome == InvestigationOutcome.Open) BuildStagePanel(inv, p);
            else
            {
                var res = Card("Nəticə");
                _ui.Text(res, inv.Outcome == InvestigationOutcome.SentToCourt ? "İş məhkəməyə göndərilib." : "İstintaq bağlanıb.", 15);
                if (inv.LegalScore >= 0) Meter(res, "Hüquqi bal", inv.LegalScore);
                if (!string.IsNullOrEmpty(inv.LegalAssessmentText)) _ui.Text(res, inv.LegalAssessmentText, 13, Theme.Muted);
                if (!string.IsNullOrEmpty(inv.CourtCaseId))
                {
                    var cc = W.Court(inv.CourtCaseId);
                    if (cc != null) _ui.Text(res, Loc.Name(cc.Court) + ": " + Loc.Name(cc.Verdict) + (cc.Sanction != Sanction.None ? " · " + Loc.Name(cc.Sanction) : ""), 15, Theme.Gold);
                    _ui.Button(res, "Məhkəmə bölməsi", () => SelectTab(Tab.Court));
                }
            }

            if (inv.Evidence.Count > 0)
            {
                var card = Card("Sübutlar");
                foreach (var e in inv.Evidence)
                {
                    var ev = e;
                    var box = _ui.VBox(card, 10, Theme.PanelAlt, 6);
                    string hex = e.State == EvidenceState.Verified ? Theme.HexGreen : e.State == EvidenceState.Unreliable ? Theme.HexRed : Theme.HexMuted;
                    _ui.Label(box, Ui.C(Loc.Name(e.Topic) + " · " + Loc.Name(e.State), hex) + "<br>" + Ui.Esc(e.Description), 13.5f);
                    if (inv.Stage == InvestigationStage.EvidenceReview && e.State == EvidenceState.Unchecked && inv.Outcome == InvestigationOutcome.Open)
                        _ui.Button(box, "Ekspertizaya göndər", () => { _s.Investigations.VerifyEvidence(inv, ev.Id); _s.World.SyncRng(); Changed(); }, Theme.BlueDark, 13.5f);
                }
            }
            if (inv.Testimonies.Count > 0)
            {
                var t = Card("Şahid ifadələri");
                foreach (var tm in inv.Testimonies)
                    _ui.Label(t, Ui.B(W.TitleOf(W.Person(tm.WitnessId))) + " " + Ui.C("(etibarlılıq " + tm.Credibility + ")", Theme.HexMuted) +
                        "<br>«" + Ui.Esc(tm.Text) + "»" + (tm.Incriminating ? Ui.C(" — ittihamedici", Theme.HexRed) : ""), 13.5f);
            }
            if (inv.Transcript.Count > 0 && inv.Stage != InvestigationStage.Interrogation)
            {
                var t = Card("Dindirmə protokolu (" + inv.Transcript.Count + " sual)");
                _ui.Button(t, "Protokola bax", () => OpenDetail(() => BuildInterrogation(inv)));
            }
        }

        void AdvanceButton(ViewGroup parent, Investigation inv, string label)
        {
            _ui.Button(parent, label, () =>
            {
                string reason;
                if (!_s.Investigations.CanAdvance(inv, out reason)) { _app.Toast(reason); return; }
                _s.Investigations.Advance(inv);
                Changed();
            }, Theme.GoldDark);
        }

        void BuildStagePanel(Investigation inv, Person p)
        {
            var card = Card("Cari mərhələ: " + Loc.Name(inv.Stage), Theme.Blue);
            switch (inv.Stage)
            {
                case InvestigationStage.Report:
                    _ui.Text(card, "Şübhə barədə məlumat qeydə alınıb. İlkin araşdırma başlamazdan əvvəl şəxsin hüquqları və vəzifəsi saxlanılır.", 13, Theme.Muted);
                    AdvanceButton(card, inv, "İlkin araşdırmaya başla");
                    break;
                case InvestigationStage.Preliminary:
                    if (inv.Evidence.Count == 0)
                    {
                        _ui.Text(card, "Təhlükəsizlik qurumu sənədləri, maliyyə məlumatlarını və yazışmaları qanuni qaydada toplayacaq.", 13, Theme.Muted);
                        _ui.Button(card, "Material topla", () => { _s.Investigations.GatherEvidence(inv); _s.World.SyncRng(); Changed(); }, Theme.BlueDark);
                    }
                    else AdvanceButton(card, inv, "Sübutların yoxlanılmasına keç");
                    break;
                case InvestigationStage.EvidenceReview:
                    _ui.Text(card, "Hər bir materialı ekspertizaya göndərin (aşağıda). Etibarsız sübutlar ittihamı zəiflədir.", 13, Theme.Muted);
                    AdvanceButton(card, inv, "Şahid ifadələrinə keç");
                    break;
                case InvestigationStage.Witnesses:
                    _ui.Text(card, "Ən çoxu " + InvestigationSystem.MaxTestimonies + " şahid dindirilə bilər. Şahidin şübhəli ilə münasibəti ifadəsinin etibarlılığına təsir edir.", 13, Theme.Muted);
                    if (inv.Testimonies.Count < InvestigationSystem.MaxTestimonies)
                        foreach (var w in _s.Investigations.WitnessCandidates(inv))
                        {
                            var witness = w;
                            int rel = p != null ? w.GetRelation(p.Id) : 0;
                            string relText = rel >= 40 ? "yaxın əlaqə" : rel <= -40 ? "düşmən münasibət" : "həmkar";
                            _ui.Button(card, "İfadə al: " + W.TitleOf(w) + " (" + relText + ")", () =>
                            {
                                _s.Investigations.TakeTestimony(inv, witness.Id);
                                _s.World.SyncRng();
                                Changed();
                            }, Theme.PanelAlt, 13.5f);
                        }
                    AdvanceButton(card, inv, "Dindirməyə keç");
                    break;
                case InvestigationStage.Interrogation:
                    _ui.Text(card, "Dindirmə yalnız qanuni prosedurla, vəkilin iştirakı ilə aparılır. Şübhəli susmaq hüququna malikdir.", 13, Theme.Muted);
                    _ui.Button(card, "Dindirmə otağı (" + inv.Transcript.Count + "/" + InterrogationSystem.MaxQuestions + ")", () => OpenDetail(() => BuildInterrogation(inv)), Theme.BlueDark);
                    AdvanceButton(card, inv, "Hüquqi qiymətləndirməyə keç");
                    break;
                case InvestigationStage.LegalAssessment:
                    if (inv.LegalScore < 0)
                        _ui.Button(card, "Hüquqi qiymətləndirmə apar", () => { _s.Investigations.Assess(inv); Changed(); }, Theme.BlueDark);
                    else
                    {
                        Meter(card, "Hüquqi bal", inv.LegalScore);
                        _ui.Text(card, inv.LegalAssessmentText ?? "", 13);
                        AdvanceButton(card, inv, "Yekunlaşdırmaya keç");
                    }
                    break;
                case InvestigationStage.Conclusion:
                    Meter(card, "Hüquqi bal", Math.Max(0, inv.LegalScore));
                    _ui.Text(card, inv.LegalAssessmentText ?? "", 13, Theme.Muted);
                    if (inv.LegalScore < 40)
                        _ui.Text(card, "Xəbərdarlıq: zəif sübutlarla məhkəməyə müraciət əsassız ittiham riski yaradır və bəraət halında ordunun etimadına zərər vurur.", 13, Theme.Red);
                    var row = ButtonRow(card);
                    Btn(row, "Məhkəməyə göndər", () =>
                    {
                        var cc = _s.SendToCourt(inv);
                        if (cc != null) _app.Toast(Loc.Name(cc.Court) + ": iclas " + Loc.Date(cc.HearingDay));
                        Changed();
                    }, Theme.GoldDark);
                    Btn(row, "İşi bağla", () => { _s.CloseInvestigation(inv, "sübut kifayət etmədi"); Changed(); });
                    break;
            }

            if (inv.Stage >= InvestigationStage.Preliminary && p != null && p.Status != PersonStatus.Detained)
                _ui.Button(card, "Şübhəlini saxla (qanuni əsasla)", () => Dlg.Confirm(
                    "Saxlanılma " + SecuritySystem.MaxDetentionDays + " gündən artıq ola bilməz. Yüksək vəzifəli şəxsin saxlanılması hərbi rəhbərliyin münasibətinə təsir edə bilər. Davam edilsin?",
                    "Saxla", () =>
                    {
                        string err = _s.Security.Detain(p);
                        if (err != null) _app.Toast(err);
                        Changed();
                    }), Theme.RedDark, 13.5f);
            if (inv.Stage < InvestigationStage.Conclusion)
                _ui.Button(card, "İstintaqa xitam ver", () => Dlg.Confirm("İstintaq bağlansın? Şəxs saxlanılıbsa azad ediləcək.", "Bağla", () =>
                {
                    _s.CloseInvestigation(inv, "istintaqa xitam verildi");
                    Changed();
                }), Theme.PanelHi, 13.5f);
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
            var head = _ui.HBox(_content, 10);
            head.SetPadding(_ui.Dp(12), _ui.Dp(12), _ui.Dp(12), _ui.Dp(12));
            head.Background = _ui.Rounded(Theme.Panel);
            if (p != null) _ui.Image(head, Portraits.Get(p), 80);
            var info = new LinearLayout(_app) { Orientation = Orientation.Vertical };
            _ui.Add(head, info, 0, 1);
            _ui.Text(info, "Dindirmə otağı", 17, Theme.Gold, true);
            _ui.Text(info, (p != null ? W.TitleOf(p) : "") + "\n" + Loc.Name(inv.Type), 13.5f);
            _ui.Label(info, (inv.LawyerPresent ? Ui.C("Vəkil iştirak edir", Theme.HexGreen) : Ui.C("Vəkil yoxdur — ifadələr sübut kimi qəbul edilməyəcək", Theme.HexRed)) +
                "<br>Ziddiyyətlər: " + inv.Contradictions + (inv.VoluntaryStatement ? Ui.C(" · könüllü ifadə alınıb", Theme.HexGold) : "") +
                (inv.SuspectSilent ? Ui.C(" · susmaq hüququndan istifadə edir", Theme.HexMuted) : ""), 12.5f);

            var log = Card("Protokol");
            if (inv.Transcript.Count == 0) _ui.Text(log, "Sual verilməyib.", 13.5f, Theme.Muted);
            foreach (var l in inv.Transcript)
            {
                var q = _ui.VBox(log, 10, Theme.BlueDark, 8);
                _ui.Label(q, Ui.B("Müstəntiq:") + " " + Ui.Esc(l.QuestionText), 13.5f);
                var a = _ui.VBox(log, 10, l.Contradiction ? Theme.RedDark : Theme.PanelAlt, 4);
                _ui.Label(a, Ui.B((p != null ? p.LastName : "Şübhəli") + ":") + " " + Ui.Esc(l.Answer) +
                    (l.Contradiction ? "<br>" + Ui.C("ZİDDİYYƏT QEYDƏ ALINDI", Theme.HexGold) : ""), 13.5f);
            }

            var cmp = _s.Interrogation.CompareAnswers(inv);
            if (cmp.Count > 0)
            {
                var c = Card("Cavabların müqayisəsi");
                foreach (var line in cmp) _ui.Text(c, "• " + line, 13.5f);
            }

            string reason;
            if (!_s.Interrogation.CanAsk(inv, out reason)) { _ui.Text(_content, reason, 13.5f, Theme.Muted); return; }
            var qs = Card("Sual seçin (" + inv.Transcript.Count + "/" + InterrogationSystem.MaxQuestions + ")", Theme.Blue);
            foreach (var qt in TopicQuestions)
            {
                var qq = qt;
                _ui.Button(qs, Loc.Name(qt), () => Ask(inv, qq, null), Theme.PanelAlt, 13.5f);
            }
            _ui.Button(qs, "Sübut təqdim et", () =>
            {
                var usable = inv.Evidence.FindAll(e => e.State != EvidenceState.Unchecked);
                if (usable.Count == 0) { _app.Toast("Yoxlanılmış sübut yoxdur."); return; }
                var labels = new List<string>();
                var hints = new List<string>();
                foreach (var e in usable) { labels.Add(e.Description); hints.Add(Loc.Name(e.Topic) + " · " + Loc.Name(e.State) + (e.PresentedInInterrogation ? " · artıq təqdim olunub" : "")); }
                Dlg.Choose("Hansı sübut təqdim edilsin?", labels, i => Ask(inv, QuestionType.PresentEvidence, usable[i].Id), hints);
            }, Theme.BlueDark);
            var row2 = ButtonRow(qs);
            Btn(row2, "Könüllü ifadə imkanı", () => Ask(inv, QuestionType.OfferCooperation, null), Theme.GreenDark);
            Btn(row2, "İttihamı bildir", () => Ask(inv, QuestionType.DirectAccusation, null), Theme.RedDark);
        }

        void Ask(Investigation inv, QuestionType q, string evidenceId)
        {
            _s.Interrogation.Ask(inv, q, evidenceId);
            _s.World.SyncRng();
            Render(false);
        }

        // ================================================================ Məhkəmə

        void BuildCourt()
        {
            foreach (var ct in new[] { CourtType.Military, CourtType.Civil })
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
                if (n == 0) _ui.Text(card, "İş yoxdur.", 13.5f, Theme.Muted);
            }
        }

        void CourtCard(LinearLayout parent, CourtCase c)
        {
            var p = W.Person(c.DefendantId);
            var box = _ui.VBox(parent, 10, Theme.PanelAlt, 8);
            if (p != null) PersonRow(box, p, "Təqsirləndirilən", () => OpenDossier(p));
            Field(box, "İttiham", Loc.Name(c.Charge));
            Field(box, "Sübut balı", c.EvidenceScore.ToString());
            if (c.Verdict == Verdict.Pending)
            {
                Field(box, "Məhkəmə iclası", Loc.Date(c.HearingDay), Theme.Gold);
                _ui.Text(box, "Məhkəmə müstəqildir və hökmü yalnız sübutlara əsasən çıxaracaq.", 12.5f, Theme.Muted);
                return;
            }
            Field(box, "Hökm", Loc.Name(c.Verdict), c.Verdict == Verdict.Guilty ? Theme.Red : Theme.Green);
            if (!string.IsNullOrEmpty(c.Summary)) _ui.Text(box, c.Summary, 12.5f, Theme.Muted);
            if (c.Verdict != Verdict.Guilty) return;
            if (c.Sanction == Sanction.None)
            {
                int left = Math.Max(0, CourtSystem.SanctionDeadlineDays - (_s.State.Day - c.DecidedDay));
                _ui.Text(box, "Tədbir seçilməlidir (qalan müddət: " + left + " gün, əks halda vəzifədən azad ediləcək).", 13.5f, Theme.Gold);
                foreach (var sanction in _s.Courts.AvailableSanctions(c))
                {
                    var sn = sanction;
                    var opt = _ui.VBox(box, 8, Theme.Panel, 6);
                    _ui.Button(opt, Loc.Name(sanction), () => { _s.Courts.ApplySanction(c, sn); Changed(); },
                        sanction == Sanction.CourtSentence ? Theme.RedDark : Theme.BlueDark, 14);
                    _ui.Text(opt, CourtSystem.SanctionHint(c.Charge, sanction), 12, Theme.Muted);
                }
            }
            else Field(box, "Tətbiq edilən tədbir", Loc.Name(c.Sanction), Theme.Gold);
        }
    }
}
