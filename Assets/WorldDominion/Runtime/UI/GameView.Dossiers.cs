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
        int _dossierFilter; // 0 hamısı, 1 hərbi, 2 mülki, 3 təhlükəsizlik, 4 xidmətdən kənar

        void BuildDossiers()
        {
            var row = UIKit.HRow(_content, 8);
            string[] names = { "Hamısı", "Hərbi", "Mülki", "Təhlükəsizlik", "Arxiv" };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                UIKit.Flex(UIKit.Button(row.transform, names[i], () => { _dossierFilter = idx; RenderContent(true); },
                    _dossierFilter == idx ? Theme.GoldDark : Theme.Panel, Theme.FontSmall - 2, 72));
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
            UIKit.Label(_content, list.Count + " şəxs", Theme.FontSmall, Theme.Muted);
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
            var top = UIKit.HRow(_content, 24, 24, Theme.Panel, "Head");
            top.childAlignment = TextAnchor.MiddleLeft;
            var img = UIKit.Rect("Portrait", top.transform).gameObject.AddComponent<RawImage>();
            img.texture = PortraitFactory.Get(p);
            UIKit.Layout(img, 220, 220, 0, -1, 220, 220);
            var info = UIKit.VList(top.transform, 6, 0);
            UIKit.Layout(info, -1, -1, 1);
            UIKit.Label(info.transform, p.FullName, Theme.FontTitle, Theme.Text, FontStyle.Bold);
            UIKit.Label(info.transform, Loc.Name(p.Rank), Theme.FontBody, Theme.Gold);
            UIKit.Label(info.transform, Loc.Name(p.Position), Theme.FontSmall + 2, Theme.Muted);
            UIKit.Label(info.transform, Loc.Name(p.Status), Theme.FontSmall + 2, StatusColor(p.Status) == Theme.Muted ? Theme.Green : StatusColor(p.Status), FontStyle.Bold);

            var data = Card("Şəxsi məlumatlar");
            Field(data, "Yaş", p.Age(W.Year).ToString());
            Field(data, "Vətəndaşlıq", p.Citizenship);
            Field(data, "Kateqoriya", Loc.Name(p.Category));
            Field(data, "Rütbə", Loc.Name(p.Rank));
            Field(data, "Vəzifə", Loc.Name(p.Position));
            Field(data, "Hazırkı status", Loc.Name(p.Status));
            Field(data, "İntizam vəziyyəti", _s.Personnel.DisciplineState(p));
            int rel = _s.Personnel.AssessedReliability(p);
            Meter(data, "Etibarlılıq göstəricisi (qiymətləndirmə)", rel);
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
                UIKit.Label(service, UIKit.Colorize(e.Day < 0 ? Loc.Year(e.Day).ToString() : Loc.Date(e.Day), Theme.Muted) + "  " + e.Text, Theme.FontSmall + 1);
            }

            var awards = Card("Mükafatlar");
            if (p.Awards.Count == 0) UIKit.Label(awards, "Yoxdur", Theme.FontSmall + 1, Theme.Muted);
            foreach (var a in p.Awards) UIKit.Label(awards, "• " + a, Theme.FontSmall + 1);

            var warns = Card("Xəbərdarlıqlar", Theme.Red);
            if (p.Warnings.Count == 0) UIKit.Label(warns, "Yoxdur", Theme.FontSmall + 1, Theme.Muted);
            foreach (var w in p.Warnings)
                UIKit.Label(warns, UIKit.Colorize(w.Day < 0 ? "arxiv" : Loc.Date(w.Day), Theme.Muted) + "  " + w.Text, Theme.FontSmall + 1);

            var invs = Card("İstintaq tarixçəsi");
            if (p.InvestigationIds.Count == 0) UIKit.Label(invs, "Barəsində istintaq aparılmayıb.", Theme.FontSmall + 1, Theme.Muted);
            foreach (var id in p.InvestigationIds)
            {
                var inv = W.Investigation(id);
                if (inv == null) continue;
                var i2 = inv;
                string state = inv.Outcome == InvestigationOutcome.Open ? Loc.Name(inv.Stage)
                    : inv.Outcome == InvestigationOutcome.SentToCourt ? "Məhkəməyə göndərilib" : "Bağlanıb";
                UIKit.Button(invs, Loc.Date(inv.OpenedDay) + " — " + Loc.Name(inv.Type) + " (" + state + ")", () => OpenInvestigation(i2), Theme.PanelAlt, Theme.FontSmall + 1, 76);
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
                UIKit.Button(rels, W.TitleOf(o) + " — " + kind, () => OpenDossier(other), r.Value >= 0 ? Theme.PanelAlt : Theme.RedDark, Theme.FontSmall + 1, 76);
            }
            if (rc == 0) UIKit.Label(rels, "Qeydə alınmış mühüm əlaqə yoxdur.", Theme.FontSmall + 1, Theme.Muted);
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
                    hints.Add(holder != null && holder != p && pos != Position.CorpsCommander && pos != Position.DivisionCommander && pos != Position.StaffOfficer && pos != Position.SecurityOfficer
                        ? "Hazırda: " + W.TitleOf(holder) + " (ehtiyata keçiriləcək)" : "");
                }
                _app.Modals.Choose("Yeni vəzifə: " + p.FullName, labels, i =>
                {
                    if (posList[i] == Position.SecurityChief) _s.Security.AppointHead(p);
                    else _s.Personnel.Appoint(p, posList[i]);
                    _app.Modals.Toast("Təyinat həyata keçirildi.");
                    Changed();
                }, hints);
            }, Theme.BlueDark);
            if (p.Category != PersonCategory.Civil)
            {
                Btn(r1, "Rütbəni artır", () => { if (_s.Personnel.ChangeRank(p, 1)) Changed(); else _app.Modals.Toast("Ən yüksək rütbədir."); }, Theme.GreenDark);
                Btn(r1, "Rütbəni azalt", () => _app.Modals.Confirm("Rütbənin aşağı salınması şəxsin sədaqətini kəskin azaldacaq. Davam edilsin?", "Azalt",
                    () => { _s.Personnel.ChangeRank(p, -1); Changed(); }), Theme.RedDark);
            }

            var r2 = ButtonRow(card);
            Btn(r2, "Təltif et", () =>
            {
                _app.Modals.Choose("Təltif", PersonnelSystem.AwardNames, i => { _s.Personnel.Award(p, PersonnelSystem.AwardNames[i]); Changed(); });
            }, Theme.GoldDark);
            Btn(r2, "Xəbərdarlıq et", () =>
            {
                var reasons = new[] { "Xidməti vəzifələrə səhlənkar münasibət", "Subordinasiyanın pozulması", "Siyasi bəyanatlar", "Hesabatlılıq qaydalarının pozulması" };
                _app.Modals.Choose("Xəbərdarlığın səbəbi", reasons, i => { _s.Personnel.Warn(p, reasons[i]); Changed(); });
            });

            var r3 = ButtonRow(card);
            var active = _s.Investigations.ActiveFor(p);
            if (active == null)
                Btn(r3, "İstintaq başlat", () =>
                {
                    var types = (CaseType[])Enum.GetValues(typeof(CaseType));
                    var labels = new List<string>();
                    foreach (var t in types) labels.Add(Loc.Name(t));
                    _app.Modals.Choose("İstintaqın mövzusu", labels, i =>
                    {
                        var inv = _s.OpenInvestigation(p, types[i], "Prezidentin göstərişi");
                        Changed();
                        OpenInvestigation(inv);
                    }, new[] { "", "", "", "", "", "" });
                }, Theme.GoldDark);
            else Btn(r3, "İstintaq işi", () => OpenInvestigation(active), Theme.GoldDark);
            if (p.Category == PersonCategory.Security && _s.State.Agency.HeadId != p.Id)
                Btn(r3, "Qurumun rəhbəri et", () => { _s.Security.AppointHead(p); Changed(); }, Theme.BlueDark);

            var r4 = ButtonRow(card);
            Btn(r4, "Vəzifədən azad et", () =>
            {
                bool justified = p.Suspicion > 30 || p.Warnings.Count >= 2;
                _app.Modals.Confirm(justified
                        ? "Şəxs vəzifədən azad edilsin? Tərəfdarlarının sədaqəti azalacaq."
                        : "Bu şəxs barədə rəsmi əsas (xəbərdarlıq və ya hesabat) yoxdur. Əsassız azad etmə ordunun etimadını və institutların nüfuzunu azaldacaq. Davam edilsin?",
                    "Azad et", () => { _s.Personnel.Dismiss(p, justified, "Prezidentin fərmanı"); Changed(); });
            }, Theme.RedDark);
            Btn(r4, "Təqaüdə göndər", () => _app.Modals.Confirm(p.FullName + " təqaüdə göndərilsin?", "Təsdiq", () => { _s.Personnel.Retire(p, "Prezidentin fərmanı"); Changed(); }));
        }
    }
}
