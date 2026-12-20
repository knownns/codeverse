using System;
using System.Collections.Generic;
using Android.App;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;
using Person = WorldDominion.Core.Model.Person;

namespace WorldDominion.Android.UI
{
    /// <summary>Qərar, təsdiq, seçim və mətn daxil etmə pəncərələri.</summary>
    public class Dialogs
    {
        readonly Activity _act;
        readonly Ui _ui;
        readonly List<AlertDialog> _open = new List<AlertDialog>();

        public Dialogs(Activity act, Ui ui) { _act = act; _ui = ui; }

        public bool CloseTop()
        {
            if (_open.Count == 0) return false;
            var d = _open[_open.Count - 1];
            _open.RemoveAt(_open.Count - 1);
            d.Dismiss();
            return true;
        }

        public void CloseAll() { while (CloseTop()) { } }

        /// <summary>Karkas: başlıq, sürüşdürülə bilən gövdə, alt düymələr.</summary>
        public LinearLayout Open(string title, Color accent, out LinearLayout footer, bool cancelable = true)
        {
            var root = new LinearLayout(_act) { Orientation = Orientation.Vertical };
            root.SetPadding(_ui.Dp(18), _ui.Dp(18), _ui.Dp(18), _ui.Dp(14));
            root.Background = _ui.Rounded(Theme.Panel, 14);

            var strip = new View(_act);
            strip.Background = _ui.Rounded(accent, 3);
            root.AddView(strip, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, _ui.Dp(5)));
            _ui.Label(root, Ui.Esc(title), 20, Theme.Text, true);

            var scroll = new ScrollView(_act);
            var body = new LinearLayout(_act) { Orientation = Orientation.Vertical };
            body.SetPadding(0, _ui.Dp(6), 0, _ui.Dp(6));
            scroll.AddView(body);
            root.AddView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

            footer = new LinearLayout(_act) { Orientation = Orientation.Vertical };
            root.AddView(footer, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

            var dlg = new AlertDialog.Builder(_act).SetView(root).SetCancelable(cancelable).Create();
            dlg.DismissEvent += (s, e) => _open.Remove(dlg);
            dlg.Show();
            var w = dlg.Window;
            if (w != null)
            {
                w.SetBackgroundDrawable(new global::Android.Graphics.Drawables.ColorDrawable(Color.Transparent));
                var dm = _act.Resources.DisplayMetrics;
                w.SetLayout((int)(dm.WidthPixels * 0.94f), (int)(dm.HeightPixels * 0.86f));
            }
            _open.Add(dlg);
            return body;
        }

        public void Message(string title, string text, Action onClose = null)
        {
            LinearLayout footer;
            var body = Open(title, Theme.Blue, out footer);
            _ui.Text(body, text);
            _ui.Button(footer, "Bağla", () => { CloseTop(); onClose?.Invoke(); });
        }

        public void Confirm(string text, string ok, Action onOk, string title = "Təsdiq")
        {
            LinearLayout footer;
            var body = Open(title, Theme.Gold, out footer);
            _ui.Text(body, text);
            var row = _ui.Row(footer);
            _ui.RowButton(row, "Ləğv et", () => CloseTop());
            _ui.RowButton(row, ok, () => { CloseTop(); onOk(); }, Theme.GoldDark);
        }

        public void Choose(string title, IList<string> options, Action<int> onPick, IList<string> hints = null)
        {
            LinearLayout footer;
            var body = Open(title, Theme.Blue, out footer);
            for (int i = 0; i < options.Count; i++)
            {
                int idx = i;
                _ui.Button(body, options[i], () => { CloseTop(); onPick(idx); }, Theme.PanelAlt);
                if (hints != null && i < hints.Count && !string.IsNullOrEmpty(hints[i]))
                    _ui.Text(body, hints[i], 12.5f, Theme.Muted);
            }
            _ui.Button(footer, "Ləğv et", () => CloseTop());
        }

        public void PickPerson(string title, IList<Person> persons, World w, Action<Person> onPick)
        {
            LinearLayout footer;
            var body = Open(title, Theme.Gold, out footer);
            if (persons.Count == 0) _ui.Text(body, "Uyğun namizəd yoxdur.", 15, Theme.Muted);
            foreach (var p in persons)
            {
                var person = p;
                var row = _ui.HBox(body, 6);
                row.SetPadding(_ui.Dp(10), _ui.Dp(8), _ui.Dp(10), _ui.Dp(8));
                row.Background = _ui.Rounded(Theme.PanelAlt);
                row.Clickable = true;
                row.Click += (s, e) => { CloseTop(); onPick(person); };
                _ui.Image(row, Portraits.Get(person), 52);
                _ui.Label(row, Ui.B(w.TitleOf(person)) + "<br>" + Ui.C(Loc.Name(person.Position) + " · təcrübə " + person.Experience + " · liderlik " + person.Leadership, Theme.HexMuted), 13.5f, null, false, GravityFlags.Start, 1);
            }
            _ui.Button(footer, "Ləğv et", () => CloseTop());
        }

        public void Prompt(string title, string initial, string ok, Action<string> onOk)
        {
            LinearLayout footer;
            var body = Open(title, Theme.Gold, out footer);
            var input = new EditText(_act) { Text = initial };
            input.SetTextColor(Theme.Text);
            input.SetSingleLine(true);
            input.Background = _ui.Rounded(Theme.Background, 8);
            input.SetPadding(_ui.Dp(12), _ui.Dp(12), _ui.Dp(12), _ui.Dp(12));
            _ui.Add(body, input, 8);
            var row = _ui.Row(footer);
            _ui.RowButton(row, "Ləğv et", () => CloseTop());
            _ui.RowButton(row, ok, () =>
            {
                string v = string.IsNullOrWhiteSpace(input.Text) ? initial : input.Text.Trim();
                CloseTop();
                onOk(v);
            }, Theme.GoldDark);
        }

        /// <summary>Hadisənin qərar pəncərəsi: səbəblər, iştirakçılar, risklər, nəticələr.</summary>
        public void ShowEvent(GameEvent e, GameSession s, Action onResolved)
        {
            bool critical = e.Kind == EventKind.CoupAttempt;
            LinearLayout footer;
            var body = Open(e.Title, critical ? Theme.Red : Theme.Gold, out footer, !critical);
            _ui.Text(body, Loc.Date(e.Day), 12.5f, Theme.Muted);
            _ui.Text(body, e.Description, 15);

            if (e.Causes.Count > 0)
            {
                _ui.Text(body, "Səbəblər", 16, Theme.Gold, true);
                foreach (var c in e.Causes) _ui.Text(body, "• " + c, 14);
            }
            if (e.ParticipantIds.Count > 0)
            {
                _ui.Text(body, "İştirakçılar", 16, Theme.Gold, true);
                foreach (var id in e.ParticipantIds)
                {
                    var p = s.World.Person(id);
                    if (p != null) _ui.Label(body, "• " + Ui.Esc(s.World.TitleOf(p)) + Ui.C(" — " + Loc.Name(p.Position), Theme.HexMuted), 14);
                }
            }
            if (e.Risks.Count > 0)
            {
                _ui.Text(body, "Risklər", 16, Theme.Red, true);
                foreach (var r in e.Risks) _ui.Text(body, "• " + r, 14);
            }

            _ui.Text(body, "Qərar variantları", 16, Theme.Gold, true);
            for (int i = 0; i < e.Options.Count; i++)
            {
                int idx = i;
                var o = e.Options[i];
                var box = _ui.VBox(body, 10, Theme.PanelAlt, 8);
                _ui.Button(box, o.Label, () =>
                {
                    CloseTop();
                    s.Choose(e, idx);
                    onResolved?.Invoke();
                }, critical && i == 0 ? Theme.RedDark : Theme.BlueDark);
                if (!string.IsNullOrEmpty(o.Hint)) _ui.Text(box, o.Hint, 12.5f, Theme.Muted);
                if (o.Effects.Count > 0)
                {
                    var parts = new List<string>();
                    foreach (var fx in o.Effects)
                    {
                        string t = Loc.Short(fx.Indicator) + " " + Loc.Signed(fx.Delta);
                        if (fx.DelayTurns > 0 || fx.Duration > 1) t += " (uzunmüddətli)";
                        parts.Add(Ui.C(t, fx.Delta >= 0 ? Theme.HexGreen : Theme.HexRed));
                    }
                    _ui.Label(box, string.Join(" &nbsp; ", parts), 12.5f);
                }
            }
            if (!critical) _ui.Button(footer, "Sonra qərar ver", () => CloseTop());
        }
    }
}
