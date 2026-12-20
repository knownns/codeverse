using System;
using System.Collections.Generic;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;
using WorldDominion.Core.Systems;

namespace WorldDominion.Android.UI
{
    /// <summary>Əsas oyun ekranı: başlıq, göstəricilər, bölmələr və məzmun.</summary>
    public partial class GameScreen
    {
        enum Tab { Overview, Security, Counterintel, Dossiers, Investigations, Detained, Court, Crisis, Archive, World, Menu }

        static readonly string[] TabNames =
        {
            "Xülasə", "Daxili Təhlükəsizlik", "Hərbi Əks-Kəşfiyyat", "Şəxsi Dosyelər", "İstintaqlar",
            "Saxlanılan Şəxslər", "Hərbi Məhkəmə", "Siyasi Böhranlar", "Hadisələr Arxivi", "Dünya", "Menyu"
        };

        readonly MainActivity _app;
        readonly GameSession _s;
        readonly Ui _ui;
        World W { get { return _s.World; } }
        Dialogs Dlg { get { return _app.Dialogs; } }

        LinearLayout _header, _indicators, _alert, _tabs, _content;
        ScrollView _scroll;
        HorizontalScrollView _tabScroll;
        Tab _tab = Tab.Overview;
        Action _detail;
        readonly Stack<Action> _detailStack = new Stack<Action>();

        public GameScreen(MainActivity app, GameSession s) { _app = app; _s = s; _ui = app.Ui; }

        public void Build(LinearLayout page)
        {
            _header = _ui.HBox(page, 0);
            _indicators = _ui.VBox(page, 0, null, 8);
            _alert = _ui.VBox(page, 0, null, 4);
            _tabScroll = new HorizontalScrollView(_app) { HorizontalScrollBarEnabled = false };
            _tabs = new LinearLayout(_app) { Orientation = Orientation.Horizontal };
            _tabScroll.AddView(_tabs);
            _ui.Add(page, _tabScroll, 8);
            _content = _app.ScrollArea(page, out _scroll);
            Refresh();
            ShowPendingIfCritical();
        }

        public void Refresh()
        {
            BuildHeader();
            BuildIndicators();
            BuildAlert();
            BuildTabs();
            Render(false);
        }

        void Changed() { Refresh(); }

        void BuildHeader()
        {
            _header.RemoveAllViews();
            var def = W.PlayerDef;
            _ui.Label(_header, Ui.B(def.Name) + "<br>" + Ui.C(_s.DateText + " · həftə " + _s.State.Turn, Theme.HexMuted), 16, null, false, GravityFlags.CenterVertical, 1);
            string reason;
            bool can = _s.CanAdvance(out reason);
            _ui.Button(_header, "Növbəti həftə", NextTurn, can ? Theme.GoldDark : Theme.PanelHi, 15);
        }

        void BuildIndicators()
        {
            _indicators.RemoveAllViews();
            var c = W.Player;
            LinearLayout row = null;
            for (int i = 0; i < CountryState.IndicatorCount; i++)
            {
                if (i % 4 == 0) row = _ui.HBox(_indicators, i == 0 ? 0 : 6);
                var ind = (Indicator)i;
                float v = c.Get(ind);
                var cell = new LinearLayout(_app) { Orientation = Orientation.Vertical };
                cell.SetPadding(_ui.Dp(6), _ui.Dp(6), _ui.Dp(6), _ui.Dp(6));
                cell.Background = _ui.Rounded(Theme.Panel, 8);
                cell.SetGravity(GravityFlags.CenterHorizontal);
                _ui.Add(row, cell, 0, 1);
                var l = _ui.Label(cell, Ui.Esc(Loc.Short(ind)), 11, Theme.Muted, false, GravityFlags.Center);
                l.SetSingleLine(true);
                l.Ellipsize = global::Android.Text.TextUtils.TruncateAt.End;
                _ui.Label(cell, v.ToString("0"), 16, Theme.ForValue(v), true, GravityFlags.Center);
                _ui.Bar(cell, v, Theme.ForValue(v), 4);
            }
        }

        void BuildAlert()
        {
            _alert.RemoveAllViews();
            if (_s.State.GameOver)
            {
                _ui.Button(_alert, "Oyun bitib: " + _s.State.GameOverReason, ShowGameOver, Theme.RedDark, 13.5f);
                return;
            }
            var pending = _s.Events.Pending();
            if (pending.Count == 0) return;
            bool critical = _s.Events.HasBlockingEvent();
            _ui.Button(_alert, (critical ? "TƏCİLİ: " : "") + "Gözləyən qərarlar: " + pending.Count, OpenFirstPending, critical ? Theme.RedDark : Theme.BlueDark, 15);
        }

        void BuildTabs()
        {
            _tabs.RemoveAllViews();
            for (int i = 0; i < TabNames.Length; i++)
            {
                var t = (Tab)i;
                string label = TabNames[i];
                int badge = Badge(t);
                if (badge > 0) label += " (" + badge + ")";
                _ui.Button(_tabs, label, () => SelectTab(t), t == _tab ? Theme.GoldDark : Theme.Panel, 13.5f, 0, 44);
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
            Render(true);
        }

        void Render(bool top)
        {
            _content.RemoveAllViews();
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
                global::Android.Util.Log.Error("WorldDominion", e.ToString());
                _ui.Text(_content, "Bölməni göstərmək mümkün olmadı: " + e.Message, 14, Theme.Red);
            }
            if (top) _scroll.Post(() => _scroll.ScrollTo(0, 0));
        }

        void OpenDetail(Action builder)
        {
            if (_detail != null) _detailStack.Push(_detail);
            _detail = builder;
            Render(true);
        }

        public bool Back()
        {
            if (_detail == null) return false;
            _detail = _detailStack.Count > 0 ? _detailStack.Pop() : null;
            Render(true);
            return true;
        }

        // ------------------------------------------------------------ növbə

        void NextTurn()
        {
            string reason;
            if (!_s.CanAdvance(out reason))
            {
                if (_s.State.GameOver) ShowGameOver(); else OpenFirstPending();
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
            _app.Toast(_s.DateText + (parts.Count > 0 ? " — " + string.Join(", ", parts) : " — sakit həftə"));
        }

        bool ShowPendingIfCritical()
        {
            foreach (var e in _s.Events.Pending())
                if (e.Kind == EventKind.CoupAttempt) { Dlg.ShowEvent(e, _s, AfterDecision); return true; }
            return false;
        }

        void OpenFirstPending()
        {
            var p = _s.Events.Pending();
            if (p.Count == 0) return;
            var target = p[0];
            foreach (var e in p) if (e.Kind == EventKind.CoupAttempt) target = e;
            Dlg.ShowEvent(target, _s, AfterDecision);
        }

        void AfterDecision()
        {
            Changed();
            if (_s.State.GameOver) { _app.Autosave(); ShowGameOver(); }
        }

        void ShowGameOver()
        {
            Dlg.CloseAll();
            LinearLayout footer;
            var body = Dlg.Open("Hakimiyyət itirildi", Theme.Red, out footer);
            _ui.Text(body, _s.State.GameOverReason ?? "", 15);
            _ui.Text(body, "İdarəetmə müddəti: " + _s.State.Turn + " həftə (" + Loc.Date(0) + " — " + _s.DateText + ")", 13, Theme.Muted);
            _ui.Text(body, "Sandbox rejimində əvvəlki yadda saxlamanı yükləyə və ya yeni oyuna başlaya bilərsiniz.", 13, Theme.Muted);
            _ui.Button(footer, "Arxivə bax", () => { Dlg.CloseTop(); SelectTab(Tab.Archive); });
            _ui.Button(footer, "Ana menyu", () => _app.ShowMainMenu(), Theme.GoldDark);
        }

        // ------------------------------------------------------------ köməkçilər

        LinearLayout Card(string title, Color? accent = null)
        {
            var card = _ui.VBox(_content, 14, Theme.Panel, 10);
            if (!string.IsNullOrEmpty(title))
            {
                _ui.Text(card, title, 17, accent ?? Theme.Gold, true);
                _ui.Divider(card);
            }
            return card;
        }

        void Field(ViewGroup parent, string label, string value, Color? valueColor = null)
        {
            var row = _ui.HBox(parent, 4);
            _ui.Label(row, Ui.Esc(label), 13.5f, Theme.Muted, false, GravityFlags.Start, 1);
            _ui.Label(row, Ui.Esc(value), 13.5f, valueColor ?? Theme.Text, true, GravityFlags.End, 1.3f);
        }

        void Meter(ViewGroup parent, string label, float value)
        {
            var box = _ui.VBox(parent, 0, null, 6);
            var row = _ui.HBox(box, 0);
            _ui.Label(row, Ui.Esc(label), 13.5f, Theme.Muted, false, GravityFlags.Start, 1);
            _ui.Label(row, value.ToString("0"), 13.5f, Theme.ForValue(value), true, GravityFlags.End);
            _ui.Bar(box, value, Theme.ForValue(value), 6);
        }

        LinearLayout PersonRow(ViewGroup parent, Person p, string extra, Action onClick)
        {
            var row = _ui.HBox(parent, 6);
            row.SetPadding(_ui.Dp(10), _ui.Dp(8), _ui.Dp(10), _ui.Dp(8));
            row.Background = _ui.Rounded(Theme.PanelAlt);
            row.Clickable = true;
            row.Click += (s, e) => onClick();
            _ui.Image(row, Portraits.Get(p), 56);
            _ui.Label(row, Ui.B(W.TitleOf(p)) + "<br>" + Ui.C(Loc.Name(p.Position) + " · " + Loc.Name(p.Status), StatusHex(p.Status)) +
                (string.IsNullOrEmpty(extra) ? "" : "<br>" + Ui.C(extra, Theme.HexMuted)), 13.5f, null, false, GravityFlags.Start, 1);
            return row;
        }

        static string StatusHex(PersonStatus s)
        {
            switch (s)
            {
                case PersonStatus.UnderInvestigation: return Theme.HexGold;
                case PersonStatus.Detained:
                case PersonStatus.Convicted:
                case PersonStatus.Fled: return Theme.HexRed;
                default: return Theme.HexMuted;
            }
        }

        LinearLayout ButtonRow(ViewGroup parent) { return _ui.Row(parent); }

        void Btn(LinearLayout row, string label, Action a, Color? bg = null) { _ui.RowButton(row, label, a, bg); }

        void BackButton() { _ui.Button(_content, "Geri", () => Back()); }

        void LogLine(ViewGroup parent, LogEntry l)
        {
            _ui.Label(parent, Ui.C(Loc.Date(l.Day) + " · " + Loc.Name(l.Category), Theme.HexMuted) + "<br>" + Ui.B(l.Title) + " — " + Ui.Esc(l.Text), 13.5f);
        }

        string EstimatedWord(Person p, int value)
        {
            int cap = _s.Security.Capability();
            int noise = ((p.PortraitSeed >> 3) % 41) - 20;
            int est = Math.Clamp(value + noise * (100 - cap) / 100, 0, 100);
            return Loc.TraitWord(est);
        }

        float CoupRiskEstimate()
        {
            var c = W.Player;
            float risk = (100 - c.Get(Indicator.ArmyTrust)) * 0.35f + (100 - c.Get(Indicator.MilitaryLeadership)) * 0.25f + (100 - c.Get(Indicator.Stability)) * 0.25f;
            foreach (var r in _s.State.Intel)
                if (!r.Actioned && r.Topic == CaseType.CoupConspiracy) risk += r.Confidence * 0.15f;
            return Math.Clamp(risk * 0.8f, 0, 100);
        }
    }
}
