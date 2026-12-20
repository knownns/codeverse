using System;
using System.Collections.Generic;
using UnityEngine;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Systems;

namespace WorldDominion.Runtime.UI
{
    public partial class GameView
    {
        // ================================================================ Xülasə

        /// <summary>Çevriliş riskinin oyunçuya görünən qiymətləndirməsi (gizli sui-qəsdləri birbaşa açmır).</summary>
        float CoupRiskEstimate()
        {
            var c = W.Player;
            float risk = (100 - c.Get(Indicator.ArmyTrust)) * 0.35f + (100 - c.Get(Indicator.MilitaryLeadership)) * 0.25f + (100 - c.Get(Indicator.Stability)) * 0.25f;
            foreach (var r in _s.State.Intel)
                if (!r.Actioned && r.Topic == CaseType.CoupConspiracy) risk += r.Confidence * 0.15f;
            return Mathf.Clamp(risk * 0.8f, 0, 100);
        }

        void BuildOverview()
        {
            var def = W.PlayerDef;
            var c = W.Player;
            var head = Card("Dövlət vəziyyəti");
            UIKit.Label(head, "Siz " + def.Name + " Respublikasının Prezidenti və Ali Baş Komandanısınız.", Theme.FontSmall + 2, Theme.Muted);
            for (int i = 0; i < CountryState.IndicatorCount; i++) Meter(head, Loc.Name((Indicator)i), c.Get((Indicator)i));

            var risk = Card("Təhlükə qiymətləndirməsi", Theme.Red);
            float cr = CoupRiskEstimate();
            string level = cr > 60 ? "YÜKSƏK" : cr > 35 ? "ORTA" : "AŞAĞI";
            UIKit.Label(risk, "Hərbi çevriliş riski: " + UIKit.Colorize(level, cr > 60 ? Theme.Red : cr > 35 ? Theme.Gold : Theme.Green), Theme.FontBody, Theme.Text, FontStyle.Bold);
            UIKit.Label(risk, "Qiymətləndirmə ordunun etimadına, hərbi rəhbərliyin münasibətinə, sabitliyə və əks-kəşfiyyat hesabatlarına əsaslanır.", Theme.FontSmall, Theme.Muted);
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
                    UIKit.Button(ev, e.Title, () => _app.Modals.ShowEvent(ge, _s, AfterDecision),
                        e.Kind == EventKind.CoupAttempt ? Theme.RedDark : Theme.BlueDark, Theme.FontSmall + 2, 84);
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
            UIKit.Button(news, "Bütün arxiv", () => SelectTab(Tab.Archive), Theme.PanelHi, Theme.FontSmall + 2, 76);
        }

        void LogLine(Transform parent, LogEntry l)
        {
            UIKit.Label(parent, UIKit.Colorize(Loc.Date(l.Day) + " · " + Loc.Name(l.Category), Theme.Muted) + "\n<b>" + l.Title + "</b> — " + l.Text, Theme.FontSmall + 1);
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
            return "";
        }

        void BuildSecurity()
        {
            var ag = _s.State.Agency;
            var card = Card(ag.Name);
            var headP = _s.Security.Head;
            if (headP != null)
            {
                UIKit.Label(card, "Rəhbər", Theme.FontSmall, Theme.Muted);
                PersonRow(card, headP, "Qiymətləndirilən etibarlılıq: " + _s.Personnel.AssessedReliability(headP), () => OpenDossier(headP));
            }
            else UIKit.Label(card, UIKit.Colorize("Qurumun rəhbəri təyin edilməyib — imkanlar kəskin azalıb.", Theme.Red), Theme.FontBody);

            Meter(card, "Qurumun imkanı", _s.Security.Capability());
            Meter(card, "Büdcə", ag.Budget);
            var row = ButtonRow(card);
            Btn(row, "Büdcə -10", () => { _s.Security.SetBudget(ag.Budget - 10); Changed(); });
            Btn(row, "Büdcə +10", () => { _s.Security.SetBudget(ag.Budget + 10); Changed(); });
            Field(card, "Prioritet", Loc.Name(ag.Focus));
            Field(card, "Aparılmış əməliyyatlar", ag.OperationsCompleted.ToString());
            Field(card, "Korrupsiya işləri", ag.CorruptionCasesOpened.ToString());
            Field(card, "Qarşısı alınmış sızmalar", ag.LeaksPrevented.ToString());

            UIKit.Button(card, "Prioriteti dəyiş", () =>
            {
                var opts = new List<string>();
                var hints = new List<string>();
                var all = (AgencyFocus[])Enum.GetValues(typeof(AgencyFocus));
                foreach (var f in all) { opts.Add(Loc.Name(f)); hints.Add(f == AgencyFocus.Balanced ? "Bütün istiqamətlər bərabər." : DepartmentText(f)); }
                _app.Modals.Choose("Qurumun prioriteti", opts, i => { _s.Security.SetFocus(all[i]); Changed(); }, hints);
            }, Theme.BlueDark, Theme.FontSmall + 2, 84);

            var r2 = ButtonRow(card);
            Btn(r2, "Rəhbər təyin et", () =>
            {
                var list = new List<Person>();
                foreach (var p in _s.State.Persons)
                    if (p.IsInService && p.Id != ag.HeadId && p.Status == PersonStatus.Active && p.Category != PersonCategory.Civil) list.Add(p);
                list.Sort((a, b) => (b.Category == PersonCategory.Security ? 1 : 0).CompareTo(a.Category == PersonCategory.Security ? 1 : 0));
                _app.Modals.PickPerson("Təhlükəsizlik qurumunun rəhbəri", list, W, p =>
                {
                    _s.Security.AppointHead(p);
                    _app.Modals.Toast(W.TitleOf(p) + " qurumun rəhbəri təyin edildi.");
                    Changed();
                });
            }, Theme.GoldDark);
            if (headP != null)
                Btn(r2, "Rəhbəri azad et", () => _app.Modals.Confirm(W.TitleOf(headP) + " vəzifədən azad edilsin? Yeni rəhbər təyin edilənə qədər qurumun imkanları azalacaq.", "Azad et", () =>
                {
                    _s.Security.DismissHead("Prezidentin qərarı");
                    Changed();
                }), Theme.RedDark);

            var deps = Card("Struktur bölmələr");
            foreach (var f in Departments)
            {
                var box = UIKit.VList(deps, 6, 16, Theme.PanelAlt, "Dept");
                UIKit.Label(box.transform, "<b>" + Loc.Name(f) + "</b>" + (ag.Focus == f ? UIKit.Colorize("  · prioritet", Theme.Gold) : ""), Theme.FontSmall + 2);
                UIKit.Label(box.transform, DepartmentText(f), Theme.FontSmall, Theme.Muted);
            }

            // Korrupsiya və sui-istifadə hesabatları
            var corr = Card("Korrupsiya və sui-istifadə hesabatları");
            int count = 0;
            for (int i = _s.State.Intel.Count - 1; i >= 0; i--)
            {
                var r = _s.State.Intel[i];
                if (r.Actioned || r.Topic == CaseType.CoupConspiracy || r.Topic == CaseType.InformationLeak) continue;
                IntelCard(corr, r);
                if (++count >= 15) break;
            }
            if (count == 0) UIKit.Label(corr, "Yeni hesabat yoxdur.", Theme.FontSmall + 2, Theme.Muted);
        }

        void IntelCard(Transform parent, IntelReport r)
        {
            var p = W.Person(r.PersonId);
            if (p == null) return;
            var box = UIKit.VList(parent, 8, 16, Theme.PanelAlt, "Intel");
            UIKit.Label(box.transform, UIKit.Colorize(Loc.Date(r.Day) + " · " + Loc.Name(r.Topic), Theme.Muted) +
                "\n<b>" + W.TitleOf(p) + "</b> — " + r.Text, Theme.FontSmall + 1);
            Meter(box.transform, "Məlumatın etibarlılığı", r.Confidence);
            var row = ButtonRow(box.transform);
            var report = r;
            if (_s.Investigations.ActiveFor(p) == null && p.IsInService)
                Btn(row, "İstintaq başlat", () =>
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
            UIKit.Label(card, "Silahlı qüvvələrdə sui-qəsd və məxfi məlumatların sızması ilə bağlı daxil olan məlumatlar. Hesabatlar səhv ola bilər — qurumun imkanı: " + _s.Security.Capability() + "/100.", Theme.FontSmall, Theme.Muted);
            int count = 0;
            for (int i = _s.State.Intel.Count - 1; i >= 0; i--)
            {
                var r = _s.State.Intel[i];
                if (r.Actioned || (r.Topic != CaseType.CoupConspiracy && r.Topic != CaseType.InformationLeak)) continue;
                IntelCard(card, r);
                if (++count >= 20) break;
            }
            if (count == 0) UIKit.Label(card, "Aktiv hesabat yoxdur.", Theme.FontSmall + 2, Theme.Muted);

            var loyal = Card("Hərbi rəhbərliyin etibarlılıq qiymətləndirməsi");
            var mil = W.InService(PersonCategory.Military);
            mil.Sort((a, b) => _s.Personnel.AssessedReliability(a).CompareTo(_s.Personnel.AssessedReliability(b)));
            foreach (var p in mil)
            {
                var person = p;
                int rel = _s.Personnel.AssessedReliability(p);
                PersonRow(loyal, p, "Etibarlılıq: " + rel + " · şübhə: " + p.Suspicion + " · ambisiya: " + EstimatedWord(p, p.Ambition), () => OpenDossier(person));
            }
        }

        /// <summary>Gizli xarakter göstəricisinin qurumun imkanından asılı təxmini təsviri.</summary>
        string EstimatedWord(Person p, int value)
        {
            int cap = _s.Security.Capability();
            int noise = ((p.PortraitSeed >> 3) % 41) - 20;
            int est = Mathf.Clamp(value + noise * (100 - cap) / 100, 0, 100);
            return Loc.TraitWord(est);
        }

        // ================================================================ Saxlanılan şəxslər

        void BuildDetained()
        {
            var card = Card("Saxlanılan şəxslər");
            UIKit.Label(card, "Qanuna görə məhkəmə qərarı olmadan saxlanılma müddəti " + SecuritySystem.MaxDetentionDays +
                " gündən artıq ola bilməz. Saxlanılan şəxsin vəkillə görüş hüququ təmin olunmalıdır.", Theme.FontSmall, Theme.Muted);
            var list = _s.Security.Detained();
            if (list.Count == 0) UIKit.Label(card, "Hazırda saxlanılan şəxs yoxdur.", Theme.FontBody, Theme.Muted);
            foreach (var p in list)
            {
                var person = p;
                int days = _s.Security.DetentionDays(p);
                var inv = _s.Investigations.ActiveFor(p);
                CourtCase pendingCase = null;
                foreach (var c in _s.State.CourtCases) if (c.DefendantId == p.Id && c.Verdict == Verdict.Pending) pendingCase = c;
                var box = UIKit.VList(card, 10, 18, Theme.PanelAlt, "Detained");
                PersonRow(box.transform, p, "Saxlanılıb: " + days + " gün", () => OpenDossier(person));
                Meter(box.transform, "Qanuni müddətdən qalan (%)", pendingCase != null ? 100 : 100f * Mathf.Max(0, SecuritySystem.MaxDetentionDays - days) / SecuritySystem.MaxDetentionDays);
                Field(box.transform, "Hüquqi əsas", inv != null ? Loc.Name(inv.Type) + " (" + Loc.Name(inv.Stage) + ")" : pendingCase != null ? "Məhkəmə prosesi" : "—");
                Field(box.transform, "Vəkillə görüş", p.LawyerAccess ? "Təmin olunur" : "Məhdudlaşdırılıb", p.LawyerAccess ? Theme.Green : Theme.Red);
                var row = ButtonRow(box.transform);
                if (inv != null) Btn(row, "İstintaq", () => OpenInvestigation(inv));
                Btn(row, p.LawyerAccess ? "Vəkili məhdudlaşdır" : "Vəkil hüququnu bərpa et", () =>
                {
                    if (person.LawyerAccess)
                        _app.Modals.Confirm("Vəkillə görüşün məhdudlaşdırılması prosessual pozuntudur: institutların nüfuzu azalacaq və dindirmə materialları məhkəmədə sübut kimi qəbul edilməyəcək. Davam edilsin?",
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
            if (pend.Count == 0) UIKit.Label(card, "Qərar gözləyən böhran yoxdur.", Theme.FontBody, Theme.Muted);
            foreach (var e in pend)
            {
                var ge = e;
                var box = UIKit.VList(card, 8, 16, Theme.PanelAlt, "Crisis");
                UIKit.Label(box.transform, "<b>" + e.Title + "</b>\n" + e.Description, Theme.FontSmall + 1);
                if (e.Kind != EventKind.CoupAttempt)
                    UIKit.Label(box.transform, UIKit.Colorize("Qərar üçün qalan müddət: " + Math.Max(0, e.ExpiresTurn - _s.State.Turn) + " həftə", Theme.Muted), Theme.FontSmall);
                UIKit.Button(box.transform, "Qərar ver", () => _app.Modals.ShowEvent(ge, _s, AfterDecision),
                    e.Kind == EventKind.CoupAttempt ? Theme.RedDark : Theme.BlueDark, Theme.FontSmall + 2, 80);
            }

            var risk = Card("Ordu daxilində gərginlik");
            float cr = CoupRiskEstimate();
            Meter(risk, "Çevriliş riski (qiymətləndirmə)", cr);
            var mil = W.InService(PersonCategory.Military);
            int rivalries = 0;
            for (int i = 0; i < mil.Count; i++)
                for (int j = i + 1; j < mil.Count; j++)
                {
                    int v = mil[i].GetRelation(mil[j].Id);
                    if (v > -50) continue;
                    rivalries++;
                    if (rivalries <= 6)
                        UIKit.Label(risk, "Rəqabət: <b>" + mil[i].LastName + "</b> – <b>" + mil[j].LastName + "</b> " + UIKit.Colorize("(" + v + ")", Theme.Red), Theme.FontSmall + 1);
                }
            if (rivalries == 0) UIKit.Label(risk, "Generallar arasında kəskin qarşıdurma qeydə alınmayıb.", Theme.FontSmall + 1, Theme.Muted);

            UIKit.Label(risk, "Siyasi ambisiyalı yüksək rütbəlilər", Theme.FontSmall + 4, Theme.Gold, FontStyle.Bold);
            int amb = 0;
            foreach (var p in mil)
            {
                string word = EstimatedWord(p, p.Ambition);
                if (word != "yüksək" && word != "çox yüksək") continue;
                var person = p;
                PersonRow(risk, p, "Ambisiya: " + word, () => OpenDossier(person));
                amb++;
            }
            if (amb == 0) UIKit.Label(risk, "Yoxdur.", Theme.FontSmall + 1, Theme.Muted);

            var history = Card("Çevriliş cəhdlərinin tarixçəsi");
            int n = 0;
            foreach (var pl in _s.State.Plots)
            {
                if (pl.Stage != PlotStage.Executed && pl.Stage != PlotStage.Exposed) continue;
                n++;
                UIKit.Label(history, Loc.Date(pl.FormedDay) + " — təşkilatçı: <b>" + W.NameOf(pl.LeaderId) + "</b>, iştirakçılar: " + pl.MemberIds.Count + " (" + Loc.Name(pl.Stage) + ")", Theme.FontSmall + 1);
            }
            if (n == 0) UIKit.Label(history, "Qeydə alınmış çevriliş cəhdi yoxdur.", Theme.FontSmall + 1, Theme.Muted);
        }

        // ================================================================ Arxiv

        int _archiveLimit = 60;
        int _archiveFilter = -1;

        void BuildArchive()
        {
            var filters = UIKit.HRow(_content, 8);
            var cats = new[] { -1, (int)LogCategory.Event, (int)LogCategory.Decision, (int)LogCategory.Investigation, (int)LogCategory.Court, (int)LogCategory.Personnel, (int)LogCategory.Security };
            var filterScroll = filters.transform;
            foreach (var cIdx in cats)
            {
                int ci = cIdx;
                string name = ci < 0 ? "Hamısı" : Loc.Name((LogCategory)ci);
                UIKit.Flex(UIKit.Button(filterScroll, name, () => { _archiveFilter = ci; _archiveLimit = 60; RenderContent(true); },
                    _archiveFilter == ci ? Theme.GoldDark : Theme.Panel, Theme.FontSmall - 3, 70));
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
            if (total == 0) UIKit.Label(card, "Qeyd yoxdur.", Theme.FontBody, Theme.Muted);
            if (total > shown)
                UIKit.Button(card, "Daha çox göstər (" + (total - shown) + ")", () => { _archiveLimit += 60; RenderContent(false); }, Theme.PanelHi, Theme.FontSmall + 2, 80);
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
            if (shown == 0) UIKit.Label(news, "Hələ ki, mühüm beynəlxalq hadisə yoxdur.", Theme.FontSmall + 1, Theme.Muted);

            var crisis = Card("Ən qeyri-sabit ölkələr (AI idarəetməsi)");
            var list = new List<CountryState>(_s.State.Countries);
            list.RemoveAll(x => x.Code == _s.State.PlayerCountryCode);
            list.Sort((a, b) => a.Get(Indicator.Stability).CompareTo(b.Get(Indicator.Stability)));
            for (int i = 0; i < Math.Min(20, list.Count); i++)
            {
                var cs = list[i];
                var def = WorldCountries.Find(cs.Code);
                if (def == null) continue;
                var box = UIKit.VList(crisis, 4, 14, Theme.PanelAlt, "Country");
                UIKit.Label(box.transform, "<b>" + def.Name + "</b> " + UIKit.Colorize("· rəhbər: " + cs.LeaderName + " · hökumət dəyişiklikləri: " + cs.GovernmentChanges, Theme.Muted), Theme.FontSmall + 1);
                Meter(box.transform, "Sabitlik", cs.Get(Indicator.Stability));
            }
        }

        // ================================================================ Menyu

        void BuildMenu()
        {
            var card = Card("Oyun");
            UIKit.Button(card, "Yeni yaddaş yerinə saxla", () =>
            {
                _app.Modals.Prompt("Yadda saxlama adı", W.PlayerDef.Name + " — " + _s.DateText, "Saxla", name =>
                {
                    bool ok = _app.SaveManual(name, 0);
                    _app.Modals.Toast(ok ? "Oyun yadda saxlanıldı." : "Yadda saxlamaq mümkün olmadı.");
                });
            }, Theme.GoldDark, Theme.FontBody, 96);
            if (_app.CurrentSlotId > 0)
                UIKit.Button(card, "Cari yaddaş yerinin üzərinə yaz", () =>
                {
                    bool ok = _app.SaveManual(W.PlayerDef.Name + " — " + _s.DateText, _app.CurrentSlotId);
                    _app.Modals.Toast(ok ? "Yadda saxlanıldı." : "Yadda saxlamaq mümkün olmadı.");
                }, Theme.PanelHi, Theme.FontBody, 96);
            UIKit.Button(card, "Yüklə", () => _app.Modals.Confirm("Cari oyun avtomatik yadda saxlanılacaq. Davam edilsin?", "Davam et", () =>
            {
                _app.Autosave();
                new MainMenuView(_app).ShowLoad();
            }), Theme.PanelHi, Theme.FontBody, 96);
            UIKit.Button(card, "Ana menyu", () => { _app.Autosave(); _app.ShowMainMenu(); }, Theme.PanelHi, Theme.FontBody, 96);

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
            foreach (var t in tips) UIKit.Label(help, "• " + t, Theme.FontSmall + 1);
        }
    }
}
