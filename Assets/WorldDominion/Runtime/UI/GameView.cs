using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Runtime.UI
{
    /// <summary>Əsas oyun ekranı: başlıq, göstəricilər, bölmələr və məzmun sahəsi.</summary>
    public partial class GameView
    {
        enum Tab { Overview, Security, Counterintel, Dossiers, Investigations, Detained, Court, Crisis, Archive, World, Menu }

        static readonly string[] TabNames =
        {
            "Xülasə", "Daxili Təhlükəsizlik", "Hərbi Əks-Kəşfiyyat", "Şəxsi Dosyelər", "İstintaqlar",
            "Saxlanılan Şəxslər", "Hərbi Məhkəmə", "Siyasi Böhranlar", "Hadisələr Arxivi", "Dünya", "Menyu"
        };

        readonly AppController _app;
        readonly GameSession _s;
        World W { get { return _s.World; } }

        RectTransform _header, _indicators, _alert, _tabs, _content;
        ScrollRect _contentScroll;
        Tab _tab = Tab.Overview;
        Action _detail;
        readonly Stack<Action> _detailStack = new Stack<Action>();

        public GameView(AppController app, GameSession s) { _app = app; _s = s; }

        public void Build(RectTransform page)
        {
            var v = UIKit.VList(page, 12, 0);
            v.padding = new RectOffset(20, 20, 16, 8);
            UIKit.Stretch(v.GetComponent<RectTransform>());

            _header = UIKit.Rect("Header", v.transform);
            _indicators = UIKit.Rect("Indicators", v.transform);
            var grid = _indicators.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.spacing = new Vector2(8, 8);
            grid.cellSize = new Vector2(252, 96);
            grid.childAlignment = TextAnchor.UpperCenter;

            _alert = UIKit.Rect("Alert", v.transform);
            var av = _alert.gameObject.AddComponent<VerticalLayoutGroup>();
            av.childControlWidth = true; av.childControlHeight = true; av.childForceExpandWidth = true; av.childForceExpandHeight = false;

            RectTransform tabsContent;
            var tabs = UIKit.Scroll(v.transform, out tabsContent, true, 10, 0);
            UIKit.Layout(tabs, 84, 84);
            _tabs = tabsContent;

            _contentScroll = UIKit.Scroll(v.transform, out _content, false, 16, 4);
            UIKit.Layout(_contentScroll, 300, -1, 1, 1);

            Refresh();
            ShowPendingIfCritical();
        }

        public void Refresh()
        {
            BuildHeader();
            BuildIndicators();
            BuildAlert();
            BuildTabs();
            RenderContent(false);
        }

        void BuildHeader()
        {
            UIKit.Clear(_header);
            var h = _header.GetComponent<HorizontalLayoutGroup>();
            if (h == null)
            {
                h = _header.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 16; h.childControlWidth = true; h.childControlHeight = true;
                h.childForceExpandWidth = false; h.childForceExpandHeight = true; h.childAlignment = TextAnchor.MiddleLeft;
            }
            var def = W.PlayerDef;
            var info = UIKit.Label(_header, "<b>" + def.Name + "</b>\n" + UIKit.Colorize(_s.DateText + " · həftə " + _s.State.Turn, Theme.Muted), Theme.FontHeader - 2);
            UIKit.Layout(info, -1, -1, 1);
            string reason;
            bool can = _s.CanAdvance(out reason);
            var b = UIKit.Button(_header, "Növbəti həftə", NextTurn, can ? Theme.GoldDark : Theme.PanelHi, Theme.FontBody, 96);
            UIKit.Layout(b, 96, -1, 0, -1, 330);
        }

        void BuildIndicators()
        {
            UIKit.Clear(_indicators);
            var grid = _indicators.GetComponent<GridLayoutGroup>();
            float width = _indicators.rect.width;
            if (width > 100) grid.cellSize = new Vector2((width - 24) / 4f, 96);
            var c = W.Player;
            for (int i = 0; i < CountryState.IndicatorCount; i++)
            {
                var ind = (Indicator)i;
                float val = c.Get(ind);
                var cell = UIKit.VList(_indicators, 4, 10, Theme.Panel, "Ind");
                cell.childAlignment = TextAnchor.MiddleCenter;
                UIKit.Label(cell.transform, Loc.Short(ind), Theme.FontSmall - 3, Theme.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
                UIKit.Label(cell.transform, val.ToString("0"), Theme.FontBody, Theme.ForValue(val), FontStyle.Bold, TextAnchor.MiddleCenter);
                UIKit.Bar(cell.transform, val, Theme.ForValue(val), 6);
            }
        }

        void BuildAlert()
        {
            UIKit.Clear(_alert);
            var pending = _s.Events.Pending();
            if (_s.State.GameOver)
            {
                UIKit.Button(_alert, "Oyun bitib: " + _s.State.GameOverReason, ShowGameOver, Theme.RedDark, Theme.FontSmall + 2, 84);
                return;
            }
            if (pending.Count == 0) return;
            bool critical = _s.Events.HasBlockingEvent();
            UIKit.Button(_alert, (critical ? "TƏCİLİ: " : "") + "Gözləyən qərarlar: " + pending.Count,
                () => OpenFirstPending(), critical ? Theme.RedDark : Theme.BlueDark, Theme.FontBody, 84);
        }

        void BuildTabs()
        {
            UIKit.Clear(_tabs);
            for (int i = 0; i < TabNames.Length; i++)
            {
                var t = (Tab)i;
                string label = TabNames[i];
                int badge = Badge(t);
                if (badge > 0) label += " (" + badge + ")";
                UIKit.Button(_tabs, label, () => SelectTab(t), t == _tab ? Theme.GoldDark : Theme.Panel, Theme.FontSmall + 2, 76);
            }
        }

        int Badge(Tab t)
        {
            switch (t)
            {
                case Tab.Investigations: return _s.Investigations.Active().Count;
                case Tab.Detained: return _s.Security.Detained().Count;
                case Tab.Counterintel:
                    int n = 0;
                    foreach (var r in _s.State.Intel) if (!r.Actioned && (r.Topic == CaseType.CoupConspiracy || r.Topic == CaseType.InformationLeak)) n++;
                    return n;
                case Tab.Court:
                    int c = 0;
                    foreach (var cc in _s.State.CourtCases) if (cc.Verdict == Verdict.Guilty && cc.Sanction == Sanction.None) c++;
                    return c;
                case Tab.Crisis: return _s.Events.Pending().Count;
            }
            return 0;
        }

        void SelectTab(Tab t)
        {
            _tab = t;
            _detail = null;
            _detailStack.Clear();
            BuildTabs();
            RenderContent(true);
        }

        void RenderContent(bool scrollTop)
        {
            UIKit.Clear(_content);
            try
            {
                if (_detail != null) _detail();
                else
                {
                    switch (_tab)
                    {
                        case Tab.Overview: BuildOverview(); break;
                        case Tab.Security: BuildSecurity(); break;
                        case Tab.Counterintel: BuildCounterintel(); break;
                        case Tab.Dossiers: BuildDossiers(); break;
                        case Tab.Investigations: BuildInvestigations(); break;
                        case Tab.Detained: BuildDetained(); break;
                        case Tab.Court: BuildCourt(); break;
                        case Tab.Crisis: BuildCrisis(); break;
                        case Tab.Archive: BuildArchive(); break;
                        case Tab.World: BuildWorld(); break;
                        case Tab.Menu: BuildMenu(); break;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                UIKit.Label(_content, "Bölməni göstərmək mümkün olmadı.", Theme.FontBody, Theme.Red);
            }
            if (scrollTop) _contentScroll.verticalNormalizedPosition = 1;
        }

        void OpenDetail(Action builder)
        {
            if (_detail != null) _detailStack.Push(_detail);
            _detail = builder;
            RenderContent(true);
        }

        /// <summary>Geri: detal səhifəsindən siyahıya qayıdır.</summary>
        public bool Back()
        {
            if (_detail == null) return false;
            _detail = _detailStack.Count > 0 ? _detailStack.Pop() : null;
            RenderContent(true);
            return true;
        }

        /// <summary>Əməliyyatdan sonra bütün ekranı yeniləyir (göstəricilər dəyişə bilər).</summary>
        void Changed()
        {
            BuildHeader();
            BuildIndicators();
            BuildAlert();
            BuildTabs();
            RenderContent(false);
        }

        // ------------------------------------------------------------ növbə

        void NextTurn()
        {
            string reason;
            if (!_s.CanAdvance(out reason))
            {
                if (_s.State.GameOver) ShowGameOver();
                else OpenFirstPending();
                return;
            }
            var report = _s.NextTurn();
            if (_s.State.Turn % 4 == 0) _app.Autosave();
            Changed();

            if (_s.State.GameOver) { _app.Autosave(); ShowGameOver(); return; }
            if (ShowPendingIfCritical()) return;

            var parts = new List<string>();
            if (report.NewEvents > 0) parts.Add(report.NewEvents + " yeni hadisə");
            if (report.NewIntel > 0) parts.Add(report.NewIntel + " kəşfiyyat məlumatı");
            if (report.Verdicts > 0) parts.Add(report.Verdicts + " məhkəmə hökmü");
            _app.Modals.Toast(_s.DateText + (parts.Count > 0 ? " — " + string.Join(", ", parts.ToArray()) : " — sakit həftə"));
        }

        bool ShowPendingIfCritical()
        {
            foreach (var e in _s.Events.Pending())
            {
                if (e.Kind == EventKind.CoupAttempt)
                {
                    _app.Modals.ShowEvent(e, _s, AfterDecision);
                    return true;
                }
            }
            return false;
        }

        void OpenFirstPending()
        {
            var p = _s.Events.Pending();
            if (p.Count == 0) return;
            GameEvent target = p[0];
            foreach (var e in p) if (e.Kind == EventKind.CoupAttempt) target = e;
            _app.Modals.ShowEvent(target, _s, AfterDecision);
        }

        void AfterDecision()
        {
            Changed();
            if (_s.State.GameOver) { _app.Autosave(); ShowGameOver(); }
        }

        void ShowGameOver()
        {
            _app.Modals.CloseAll();
            RectTransform footer;
            var body = _app.Modals.Open("Hakimiyyət itirildi", Theme.Red, out footer);
            UIKit.Label(body, _s.State.GameOverReason ?? "", Theme.FontBody);
            UIKit.Label(body, "İdarəetmə müddəti: " + _s.State.Turn + " həftə (" + Loc.Date(0) + " — " + _s.DateText + ")", Theme.FontSmall + 2, Theme.Muted);
            UIKit.Label(body, "Sandbox rejimində əvvəlki yadda saxlamanı yükləyə və ya yeni oyuna başlaya bilərsiniz.", Theme.FontSmall + 2, Theme.Muted);
            UIKit.Button(footer, "Arxivə bax", () => { _app.Modals.CloseTop(); SelectTab(Tab.Archive); }, Theme.PanelHi);
            UIKit.Button(footer, "Ana menyu", () => _app.ShowMainMenu(), Theme.GoldDark);
        }

        // ------------------------------------------------------------ köməkçilər

        Transform Card(string title, Color? accent = null)
        {
            var card = UIKit.VList(_content, 12, 24, Theme.Panel, "Card");
            if (!string.IsNullOrEmpty(title))
            {
                UIKit.Label(card.transform, title, Theme.FontHeader, accent ?? Theme.Gold, FontStyle.Bold);
                UIKit.Divider(card.transform);
            }
            return card.transform;
        }

        void Field(Transform parent, string label, string value, Color? valueColor = null)
        {
            var row = UIKit.HRow(parent, 16);
            var l = UIKit.Label(row.transform, label, Theme.FontSmall + 2, Theme.Muted);
            UIKit.Layout(l, -1, -1, 1);
            var v = UIKit.Label(row.transform, value, Theme.FontSmall + 2, valueColor ?? Theme.Text, FontStyle.Bold, TextAnchor.MiddleRight);
            UIKit.Layout(v, -1, -1, 1.4f);
        }

        void Meter(Transform parent, string label, float value)
        {
            var box = UIKit.VList(parent, 6, 0);
            var row = UIKit.HRow(box.transform, 8);
            UIKit.Layout(UIKit.Label(row.transform, label, Theme.FontSmall + 2, Theme.Muted), -1, -1, 1);
            UIKit.Label(row.transform, value.ToString("0"), Theme.FontSmall + 2, Theme.ForValue(value), FontStyle.Bold, TextAnchor.MiddleRight);
            UIKit.Bar(box.transform, value, Theme.ForValue(value), 10);
        }

        Button PersonRow(Transform parent, Person p, string extra, Action onClick)
        {
            var btn = UIKit.Button(parent, "", () => onClick(), Theme.PanelAlt, Theme.FontBody, 124);
            UIKit.Clear(btn.transform);
            var h = btn.GetComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childForceExpandWidth = false;
            h.spacing = 20;
            h.padding = new RectOffset(18, 18, 12, 12);
            var img = UIKit.Rect("Portrait", btn.transform).gameObject.AddComponent<RawImage>();
            img.texture = PortraitFactory.Get(p);
            UIKit.Layout(img, 100, 100, 0, -1, 100, 100);
            var t = UIKit.Label(btn.transform, "<b>" + W.TitleOf(p) + "</b>\n" +
                UIKit.Colorize(Loc.Name(p.Position) + " · " + Loc.Name(p.Status), StatusColor(p.Status)) +
                (string.IsNullOrEmpty(extra) ? "" : "\n" + UIKit.Colorize(extra, Theme.Muted)), Theme.FontSmall + 1);
            UIKit.Layout(t, -1, -1, 1);
            return btn;
        }

        static Color StatusColor(PersonStatus s)
        {
            switch (s)
            {
                case PersonStatus.Active: return Theme.Muted;
                case PersonStatus.UnderInvestigation: return Theme.Gold;
                case PersonStatus.Detained: return Theme.Red;
                case PersonStatus.Convicted: return Theme.Red;
                case PersonStatus.Fled: return Theme.Red;
                default: return Theme.Muted;
            }
        }

        Transform ButtonRow(Transform parent)
        {
            return UIKit.HRow(parent, 12).transform;
        }

        void Btn(Transform row, string label, Action a, Color? bg = null)
        {
            UIKit.Flex(UIKit.Button(row, label, () => a(), bg ?? Theme.PanelHi, Theme.FontSmall + 2, 84));
        }

        void BackButton()
        {
            UIKit.Button(_content, "Geri", () => Back(), Theme.PanelHi, Theme.FontBody, 84);
        }
    }
}
