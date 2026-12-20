using System;
using System.Collections.Generic;
using Android.Widget;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Systems;

namespace WorldDominion.Android.UI
{
    public partial class GameScreen
    {
        // ================================================================ Xülasə

        void BuildOverview()
        {
            var def = W.PlayerDef;
            var c = W.Player;
            var head = Card("Dövlət vəziyyəti");
            _ui.Text(head, "Siz " + def.Name + " dövlətinin Prezidenti və Ali Baş Komandanısınız.", 13, Theme.Muted);
            for (int i = 0; i < CountryState.IndicatorCount; i++) Meter(head, Loc.Name((Indicator)i), c.Get((Indicator)i));

            var risk = Card("Təhlükə qiymətləndirməsi", Theme.Red);
            float cr = CoupRiskEstimate();
            string level = cr > 60 ? "YÜKSƏK" : cr > 35 ? "ORTA" : "AŞAĞI";
            _ui.Label(risk, "Hərbi çevriliş riski: " + Ui.C(level, cr > 60 ? Theme.HexRed : cr > 35 ? Theme.HexGold : Theme.HexGreen), 15, null, true);
            _ui.Text(risk, "Qiymətləndirmə ordunun etimadına, hərbi rəhbərliyin münasibətinə, sabitliyə və əks-kəşfiyyat hesabatlarına əsaslanır.", 12.5f, Theme.Muted);
            Field(risk, "Aktiv istintaqlar", _s.Investigations.Active().Count.ToString());
            Field(risk, "Saxlanılan şəxslər", _s.Security.Detained().Count.ToString());
            int pendingCourt = 0;
            foreach (var cc in _s.State.CourtCases) if (cc.Verdict == Verdict.Pending) pendingCourt++;
            Field(risk, "Məhkəmədə baxılan işlər", pendingCourt.ToString());
            Field(risk, "Təhlükəsizlik qurumunun imkanı", _s.Security.Capability() + "/100");

            var pend = _s.Events.Pending();
            if (pend.Count > 0)
            {
                var ev = Card("Qərar gözləyən hadisələr", Theme.Blue);
                foreach (var e in pend)
                {
                    var ge = e;
                    _ui.Button(ev, e.Title, () => Dlg.ShowEvent(ge, _s, AfterDecision), e.Kind == EventKind.CoupAttempt ? Theme.RedDark : Theme.BlueDark, 14);
                }
            }

            var news = Card("Son hadisələr");
            int shown = 0;
            for (int i = _s.State.Log.Count - 1; i >= 0 && shown < 8; i--)
            {
                var l = _s.State.Log[i];
                if (l.Category == LogCategory.World) continue;
                LogLine(news, l);
                shown++;
            }
            _ui.Button(news, "Bütün arxiv", () => SelectTab(Tab.Archive));
        }

        // ================================================================ Daxili Təhlükəsizlik

        static readonly AgencyFocus[] Departments =
        {
            AgencyFocus.StateSecurity, AgencyFocus.Counterintelligence, AgencyFocus.InternalInvestigations,
            AgencyFocus.InformationProtection, AgencyFocus.AntiCorruption
        };

        static string DepartmentText(AgencyFocus f)
        {
            switch (f)
            {
                case AgencyFocus.StateSecurity: return "Konstitusiya quruluşunun qorunması, sui-qəsdlərin aşkarlanması.";
                case AgencyFocus.Counterintelligence: return "Silahlı qüvvələrdə əks-kəşfiyyat, xarici təsir və sızmaların qarşısının alınması.";
                case AgencyFocus.InternalInvestigations: return "Dövlət məmurlarının vəzifə səlahiyyətlərindən sui-istifadə halları.";
                case AgencyFocus.InformationProtection: return "Məxfi məlumatların qorunması və giriş nəzarəti.";
                case AgencyFocus.AntiCorruption: return "Dövlət qurumlarında korrupsiya və hərbi büdcə pozuntuları.";
            }
            return "Bütün istiqamətlər bərabər.";
        }

        void BuildSecurity()
        {
            var ag = _s.State.Agency;
            var card = Card(ag.Name);
            var headP = _s.Security.Head;
            if (headP != null)
            {
                _ui.Text(card, "Rəhbər", 12.5f, Theme.Muted);
                PersonRow(card, headP, "Qiymətləndirilən etibarlılıq: " + _s.Personnel.AssessedReliability(headP), () => OpenDossier(headP));
            }
            else _ui.Text(card, "Qurumun rəhbəri təyin edilməyib — imkanlar kəskin azalıb.", 15, Theme.Red);

            Meter(card, "Qurumun imkanı", _s.Security.Capability());
            Meter(card, "Büdcə", ag.Budget);
            var row = ButtonRow(card);
            Btn(row, "Büdcə -10", () => { _s.Security.SetBudget(ag.Budget - 10); Changed(); });
            Btn(row, "Büdcə +10", () => { _s.Security.SetBudget(ag.Budget + 10); Changed(); });
            Field(card, "Prioritet", Loc.Name(ag.Focus));
            Field(card, "Aparılmış əməliyyatlar", ag.OperationsCompleted.ToString());
            Field(card, "Korrupsiya işləri", ag.CorruptionCasesOpened.ToString());
            Field(card, "Qarşısı alınmış sızmalar", ag.LeaksPrevented.ToString());

            _ui.Button(card, "Prioriteti dəyiş", () =>
            {
                var all = (AgencyFocus[])Enum.GetValues(typeof(AgencyFocus));
                var opts = new List<string>();
                var hints = new List<string>();
                foreach (var f in all) { opts.Add(Loc.Name(f)); hints.Add(DepartmentText(f)); }
                Dlg.Choose("Qurumun prioriteti", opts, i => { _s.Security.SetFocus(all[i]); Changed(); }, hints);
            }, Theme.BlueDark);

            var r2 = ButtonRow(card);
            Btn(r2, "Rəhbər təyin et", () =>
            {
                var list = new List<Person>();
                foreach (var p in _s.State.Persons)
                    if (p.IsInService && p.Id != ag.HeadId && p.Status == PersonStatus.Active && p.Category != PersonCategory.Civil) list.Add(p);
                list.Sort((a, b) => (b.Category == PersonCategory.Security ? 1 : 0).CompareTo(a.Category == PersonCategory.Security ? 1 : 0));
                Dlg.PickPerson("Təhlükəsizlik qurumunun rəhbəri", list, W, p =>
                {
                    _s.Security.AppointHead(p);
                    _app.Toast(W.TitleOf(p) + " qurumun rəhbəri təyin edildi.");
                    Changed();
                });
            }, Theme.GoldDark);
            if (headP != null)
                Btn(r2, "Rəhbəri azad et", () => Dlg.Confirm(W.TitleOf(headP) + " vəzifədən azad edilsin? Yeni rəhbər təyin edilənə qədər qurumun imkanları azalacaq.", "Azad et", () =>
                {
                    _s.Security.DismissHead("Prezidentin qərarı");
                    Changed();
                }), Theme.RedDark);

            var deps = Card("Struktur bölmələr");
            foreach (var f in Departments)
            {
                var box = _ui.VBox(deps, 10, Theme.PanelAlt, 6);
                _ui.Label(box, Ui.B(Loc.Name(f)) + (ag.Focus == f ? Ui.C(" · prioritet", Theme.HexGold) : ""), 14);
                _ui.Text(box, DepartmentText(f), 12.5f, Theme.Muted);
            }

            var corr = Card("Korrupsiya və sui-istifadə hesabatları");
            int count = 0;
            for (int i = _s.State.Intel.Count - 1; i >= 0; i--)
            {
                var r = _s.State.Intel[i];
                if (r.Actioned || r.Topic == CaseType.CoupConspiracy || r.Topic == CaseType.InformationLeak) continue;
                IntelCard(corr, r);
                if (++count >= 15) break;
            }
            if (count == 0) _ui.Text(corr, "Yeni hesabat yoxdur.", 13.5f, Theme.Muted);
        }

        void IntelCard(LinearLayout parent, IntelReport r)
        {
            var p = W.Person(r.PersonId);
            if (p == null) return;
            var box = _ui.VBox(parent, 10, Theme.PanelAlt, 8);
            _ui.Label(box, Ui.C(Loc.Date(r.Day) + " · " + Loc.Name(r.Topic), Theme.HexMuted) + "<br>" + Ui.B(W.TitleOf(p)) + " — " + Ui.Esc(r.Text), 13.5f);
            Meter(box, "Məlumatın etibarlılığı", r.Confidence);
            var row = ButtonRow(box);
            var report = r;
            if (_s.Investigations.ActiveFor(p) == null && p.IsInService)
                Btn(row, "İstintaq", () =>
                {
                    var inv = _s.OpenInvestigation(p, report.Topic, "Kəşfiyyat hesabatı");
                    Changed();
                    OpenInvestigation(inv);
                }, Theme.GoldDark);
            Btn(row, "Dosye", () => OpenDossier(p));
            Btn(row, "Arxivə", () => { report.Actioned = true; Changed(); });
        }

        // ================================================================ Hərbi Əks-Kəşfiyyat

        void BuildCounterintel()
        {
            var card = Card("Əks-kəşfiyyat hesabatları", Theme.Red);
            _ui.Text(card, "Silahlı qüvvələrdə sui-qəsd və məxfi məlumatların sızması ilə bağlı məlumatlar. Hesabatlar səhv ola bilər — qurumun imkanı: " + _s.Security.Capability() + "/100.", 12.5f, Theme.Muted);
            int count = 0;
            for (int i = _s.State.Intel.Count - 1; i >= 0; i--)
            {
                var r = _s.State.Intel[i];
                if (r.Actioned || (r.Topic != CaseType.CoupConspiracy && r.Topic != CaseType.InformationLeak)) continue;
                IntelCard(card, r);
                if (++count >= 20) break;
            }
            if (count == 0) _ui.Text(card, "Aktiv hesabat yoxdur.", 13.5f, Theme.Muted);

            var loyal = Card("Hərbi rəhbərliyin etibarlılıq qiymətləndirməsi");
            var mil = W.InService(PersonCategory.Military);
            mil.Sort((a, b) => _s.Personnel.AssessedReliability(a).CompareTo(_s.Personnel.AssessedReliability(b)));
            foreach (var p in mil)
            {
                var person = p;
                PersonRow(loyal, p, "Etibarlılıq: " + _s.Personnel.AssessedReliability(p) + " · şübhə: " + p.Suspicion + " · ambisiya: " + EstimatedWord(p, p.Ambition), () => OpenDossier(person));
            }
        }

        // ================================================================ Saxlanılan şəxslər

        void BuildDetained()
        {
            var card = Card("Saxlanılan şəxslər");
            _ui.Text(card, "Qanuna görə məhkəmə qərarı olmadan saxlanılma müddəti " + SecuritySystem.MaxDetentionDays +
                " gündən artıq ola bilməz. Saxlanılan şəxsin vəkillə görüş hüququ təmin olunmalıdır.", 12.5f, Theme.Muted);
            var list = _s.Security.Detained();
            if (list.Count == 0) _ui.Text(card, "Hazırda saxlanılan şəxs yoxdur.", 15, Theme.Muted);
            foreach (var p in list)
            {
                var person = p;
                int days = _s.Security.DetentionDays(p);
                var inv = _s.Investigations.ActiveFor(p);
                CourtCase pendingCase = null;
                foreach (var c in _s.State.CourtCases) if (c.DefendantId == p.Id && c.Verdict == Verdict.Pending) pendingCase = c;
                var box = _ui.VBox(card, 10, Theme.PanelAlt, 8);
                PersonRow(box, p, "Saxlanılıb: " + days + " gün", () => OpenDossier(person));
                Meter(box, "Qanuni müddətdən qalan (%)", pendingCase != null ? 100 : 100f * Math.Max(0, SecuritySystem.MaxDetentionDays - days) / SecuritySystem.MaxDetentionDays);
                Field(box, "Hüquqi əsas", inv != null ? Loc.Name(inv.Type) + " (" + Loc.Name(inv.Stage) + ")" : pendingCase != null ? "Məhkəmə prosesi" : "—");
                Field(box, "Vəkillə görüş", p.LawyerAccess ? "Təmin olunur" : "Məhdudlaşdırılıb", p.LawyerAccess ? Theme.Green : Theme.Red);
                var row = ButtonRow(box);
                if (inv != null) Btn(row, "İstintaq", () => OpenInvestigation(inv));
                Btn(row, p.LawyerAccess ? "Vəkili məhdudlaşdır" : "Vəkili bərpa et", () =>
                {
                    if (person.LawyerAccess)
                        Dlg.Confirm("Vəkillə görüşün məhdudlaşdırılması prosessual pozuntudur: institutların nüfuzu azalacaq və dindirmə materialları məhkəmədə sübut kimi qəbul edilməyəcək. Davam edilsin?",
                            "Məhdudlaşdır", () => { _s.Security.SetLawyerAccess(person, false); Changed(); });
                    else { _s.Security.SetLawyerAccess(person, true); Changed(); }
                });
                Btn(row, "Azad et", () => { _s.Security.Release(person, "Prezidentin göstərişi ilə"); Changed(); }, Theme.BlueDark);
            }
        }

        // ================================================================ Siyasi böhranlar

        void BuildCrisis()
        {
            var pend = _s.Events.Pending();
            var card = Card("Aktiv böhranlar və qərarlar", Theme.Red);
            if (pend.Count == 0) _ui.Text(card, "Qərar gözləyən böhran yoxdur.", 15, Theme.Muted);
            foreach (var e in pend)
            {
                var ge = e;
                var box = _ui.VBox(card, 10, Theme.PanelAlt, 8);
                _ui.Label(box, Ui.B(e.Title) + "<br>" + Ui.Esc(e.Description), 13.5f);
                if (e.Kind != EventKind.CoupAttempt)
                    _ui.Text(box, "Qərar üçün qalan müddət: " + Math.Max(0, e.ExpiresTurn - _s.State.Turn) + " həftə", 12.5f, Theme.Muted);
                _ui.Button(box, "Qərar ver", () => Dlg.ShowEvent(ge, _s, AfterDecision), e.Kind == EventKind.CoupAttempt ? Theme.RedDark : Theme.BlueDark, 14);
            }

            var risk = Card("Ordu daxilində gərginlik");
            Meter(risk, "Çevriliş riski (qiymətləndirmə)", CoupRiskEstimate());
            var mil = W.InService(PersonCategory.Military);
            int rivalries = 0;
            for (int i = 0; i < mil.Count; i++)
                for (int j = i + 1; j < mil.Count; j++)
                {
                    int v = mil[i].GetRelation(mil[j].Id);
                    if (v > -50) continue;
                    rivalries++;
                    if (rivalries <= 6)
                        _ui.Label(risk, "Rəqabət: " + Ui.B(mil[i].LastName) + " – " + Ui.B(mil[j].LastName) + " " + Ui.C("(" + v + ")", Theme.HexRed), 13.5f);
                }
            if (rivalries == 0) _ui.Text(risk, "Generallar arasında kəskin qarşıdurma qeydə alınmayıb.", 13.5f, Theme.Muted);

            _ui.Text(risk, "Siyasi ambisiyalı yüksək rütbəlilər", 15, Theme.Gold, true);
            int amb = 0;
            foreach (var p in mil)
            {
                string word = EstimatedWord(p, p.Ambition);
                if (word != "yüksək" && word != "çox yüksək") continue;
                var person = p;
                PersonRow(risk, p, "Ambisiya: " + word, () => OpenDossier(person));
                amb++;
            }
            if (amb == 0) _ui.Text(risk, "Yoxdur.", 13.5f, Theme.Muted);

            var history = Card("Çevriliş cəhdlərinin tarixçəsi");
            int n = 0;
            foreach (var pl in _s.State.Plots)
            {
                if (pl.Stage != PlotStage.Executed && pl.Stage != PlotStage.Exposed) continue;
                n++;
                _ui.Label(history, Ui.Esc(Loc.Date(pl.FormedDay) + " — təşkilatçı: ") + Ui.B(W.NameOf(pl.LeaderId)) + Ui.Esc(", iştirakçılar: " + pl.MemberIds.Count + " (" + Loc.Name(pl.Stage) + ")"), 13.5f);
            }
            if (n == 0) _ui.Text(history, "Qeydə alınmış çevriliş cəhdi yoxdur.", 13.5f, Theme.Muted);
        }

        // ================================================================ Arxiv

        int _archiveLimit = 60;
        int _archiveFilter = -1;

        void BuildArchive()
        {
            var cats = new[] { -1, (int)LogCategory.Event, (int)LogCategory.Decision, (int)LogCategory.Investigation, (int)LogCategory.Court, (int)LogCategory.Personnel, (int)LogCategory.Security };
            LinearLayout row = null;
            for (int k = 0; k < cats.Length; k++)
            {
                if (k % 4 == 0) row = ButtonRow(_content);
                int ci = cats[k];
                string name = ci < 0 ? "Hamısı" : Loc.Name((LogCategory)ci);
                _ui.Button(row, name, () => { _archiveFilter = ci; _archiveLimit = 60; Render(true); }, _archiveFilter == ci ? Theme.GoldDark : Theme.Panel, 12.5f, 1, 40);
            }

            var card = Card("Hadisələr arxivi");
            int shown = 0, total = 0;
            for (int i = _s.State.Log.Count - 1; i >= 0; i--)
            {
                var l = _s.State.Log[i];
                if (l.Category == LogCategory.World) continue;
                if (_archiveFilter >= 0 && (int)l.Category != _archiveFilter) continue;
                total++;
                if (shown >= _archiveLimit) continue;
                LogLine(card, l);
                shown++;
            }
            if (total == 0) _ui.Text(card, "Qeyd yoxdur.", 15, Theme.Muted);
            if (total > shown)
                _ui.Button(card, "Daha çox göstər (" + (total - shown) + ")", () => { _archiveLimit += 60; Render(false); });
        }

        // ================================================================ Dünya

        void BuildWorld()
        {
            var news = Card("Dünya xəbərləri");
            int shown = 0;
            for (int i = _s.State.Log.Count - 1; i >= 0 && shown < 15; i--)
            {
                var l = _s.State.Log[i];
                if (l.Category != LogCategory.World) continue;
                LogLine(news, l);
                shown++;
            }
            if (shown == 0) _ui.Text(news, "Hələ ki, mühüm beynəlxalq hadisə yoxdur.", 13.5f, Theme.Muted);

            var crisis = Card("Ən qeyri-sabit ölkələr (AI idarəetməsi)");
            var list = new List<CountryState>(_s.State.Countries);
            list.RemoveAll(x => x.Code == _s.State.PlayerCountryCode);
            list.Sort((a, b) => a.Get(Indicator.Stability).CompareTo(b.Get(Indicator.Stability)));
            for (int i = 0; i < Math.Min(20, list.Count); i++)
            {
                var cs = list[i];
                var def = WorldCountries.Find(cs.Code);
                if (def == null) continue;
                var box = _ui.VBox(crisis, 10, Theme.PanelAlt, 6);
                _ui.Label(box, Ui.B(def.Name) + " " + Ui.C("· rəhbər: " + cs.LeaderName + " · hökumət dəyişiklikləri: " + cs.GovernmentChanges, Theme.HexMuted), 13.5f);
                Meter(box, "Sabitlik", cs.Get(Indicator.Stability));
            }
        }

        // ================================================================ Menyu

        void BuildMenu()
        {
            var card = Card("Oyun");
            _ui.Button(card, "Yeni yaddaş yerinə saxla", () =>
                Dlg.Prompt("Yadda saxlama adı", W.PlayerDef.Name + " — " + _s.DateText, "Saxla", name =>
                {
                    bool ok = _app.SaveManual(name, 0);
                    _app.Toast(ok ? "Oyun yadda saxlanıldı." : "Yadda saxlamaq mümkün olmadı.");
                }), Theme.GoldDark);
            if (_app.CurrentSlotId > 0)
                _ui.Button(card, "Cari yaddaş yerinin üzərinə yaz", () =>
                {
                    bool ok = _app.SaveManual(W.PlayerDef.Name + " — " + _s.DateText, _app.CurrentSlotId);
                    _app.Toast(ok ? "Yadda saxlanıldı." : "Yadda saxlamaq mümkün olmadı.");
                });
            _ui.Button(card, "Yüklə", () => Dlg.Confirm("Cari oyun avtomatik yadda saxlanılacaq. Davam edilsin?", "Davam et", () =>
            {
                _app.Autosave();
                _app.ShowLoad();
            }));
            _ui.Button(card, "Ana menyu", () => { _app.Autosave(); _app.ShowMainMenu(); });

            var help = Card("Necə idarə etməli");
            string[] tips =
            {
                "Hər «Növbəti həftə» düyməsi bir həftəlik simulyasiya aparır: generallar, nazirlər və digər ölkələr öz xarakterlərinə görə qərar qəbul edir.",
                "Ordunun etimadı və hərbi rəhbərliyin münasibəti aşağı düşdükdə ambisiyalı generallar gizli qruplar yarada bilər.",
                "Əks-kəşfiyyat hesabatları həmişə doğru deyil. Əsassız istintaq və ittihamlar ordunun və cəmiyyətin etimadını azaldır.",
                "İstintaq səkkiz mərhələdən keçir. Saxlanılma yalnız ilkin araşdırmadan sonra mümkündür və 90 günlə məhduddur.",
                "Dindirmədə sualları seçin, sübutları təqdim edin və cavabları müqayisə edin. Vəkil olmadan alınan ifadələr məhkəmədə qəbul edilmir.",
                "Məhkəmə müstəqildir: hökm yalnız sübut bazasına əsaslanır. Təqsirli bilindikdə tədbiri siz seçirsiniz.",
                "Rütbə və vəzifə ayrıca idarə olunur: generalı rütbəsini dəyişmədən başqa vəzifəyə təyin edə bilərsiniz."
            };
            foreach (var t in tips) _ui.Text(help, "• " + t, 13.5f);
        }
    }
}
