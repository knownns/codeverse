using System;
using System.Collections.Generic;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using WorldDominion.Android.Data;
using WorldDominion.Android.UI;
using UiTheme = WorldDominion.Android.UI.Theme;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Android
{
    [Activity(Label = "World Dominion", MainLauncher = true, Icon = "@drawable/icon",
        Theme = "@android:style/UiTheme.Material.NoActionBar",
        ScreenOrientation = ScreenOrientation.Portrait,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
    public class MainActivity : Activity
    {
        public Ui Ui { get; private set; }
        public Dialogs Dialogs { get; private set; }
        public SaveStore Saves { get; private set; }
        public GameSession Session { get; private set; }
        public int CurrentSlotId;

        FrameLayout _root;
        GameScreen _game;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            Window.SetStatusBarColor(UiTheme.Background);
            Window.SetNavigationBarColor(UiTheme.Background);
            Ui = new Ui(this);
            Dialogs = new Dialogs(this, Ui);
            _root = new FrameLayout(this);
            _root.SetBackgroundColor(UiTheme.Background);
            SetContentView(_root);

            try { Saves = new SaveStore(FilesDir.AbsolutePath); }
            catch (Exception e) { Log.Error("WorldDominion", "SQLite: " + e); Saves = null; }

            ShowMainMenu();
        }

        protected override void OnPause()
        {
            base.OnPause();
            Autosave();
        }

        protected override void OnDestroy()
        {
            Saves?.Dispose();
            base.OnDestroy();
        }

        public override void OnBackPressed()
        {
            if (Dialogs.CloseTop()) return;
            if (_game != null && _game.Back()) return;
            if (_game != null)
            {
                Dialogs.Confirm("Ana menyuya qayıdılsın? Oyun avtomatik yadda saxlanılacaq.", "Bəli", () => { Autosave(); ShowMainMenu(); });
                return;
            }
            base.OnBackPressed();
        }

        public LinearLayout NewScreen(int padDp = 16)
        {
            Dialogs.CloseAll();
            _root.RemoveAllViews();
            _game = null;
            var page = new LinearLayout(this) { Orientation = Orientation.Vertical };
            page.SetPadding(Ui.Dp(padDp), Ui.Dp(padDp + 8), Ui.Dp(padDp), Ui.Dp(8));
            _root.AddView(page, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
            return page;
        }

        /// <summary>Sürüşdürülə bilən məzmun sahəsi (çəki 1).</summary>
        public LinearLayout ScrollArea(LinearLayout page, out ScrollView scroll)
        {
            scroll = new ScrollView(this);
            var content = new LinearLayout(this) { Orientation = Orientation.Vertical };
            content.SetPadding(0, 0, 0, Ui.Dp(24));
            scroll.AddView(content);
            page.AddView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));
            return content;
        }

        // ------------------------------------------------------------ ana menyu

        public void ShowMainMenu()
        {
            var page = NewScreen(28);
            page.SetGravity(GravityFlags.Center);
            Ui.Label(page, "WORLD DOMINION", 34, UiTheme.Gold, true, GravityFlags.Center);
            Ui.Label(page, Ui.Esc("Daxili Təhlükəsizlik və Hərbi Böhran Sistemi"), 16, UiTheme.Muted, false, GravityFlags.Center);
            var line = new View(this);
            line.Background = Ui.Rounded(UiTheme.GoldDark, 2);
            var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Ui.Dp(2));
            lp.TopMargin = Ui.Dp(14); lp.BottomMargin = Ui.Dp(24);
            page.AddView(line, lp);

            Ui.Button(page, "Yeni oyun", ShowCountrySelect, UiTheme.GoldDark, 18, 0, 58);
            List<SaveSlotRow> slots = null;
            try { slots = Saves?.List(); } catch (Exception e) { Log.Error("WorldDominion", e.ToString()); }
            if (slots != null && slots.Count > 0)
            {
                var last = slots[0];
                var def = WorldCountries.Find(last.CountryCode);
                Ui.Button(page, "Davam et — " + (def != null ? def.Name : last.CountryCode) + ", " + Loc.Date(last.Day), () => LoadSlot(last.Id), UiTheme.BlueDark, 15, 0, 54);
                Ui.Button(page, "Yadda saxlanılmış oyunlar", ShowLoad, UiTheme.PanelHi, 15, 0, 54);
            }
            if (Saves == null) Ui.Text(page, "Diqqət: yerli verilənlər bazası açılmadı, yadda saxlama mümkün deyil.", 13, UiTheme.Red);
            Ui.Label(page, Ui.Esc("Sandbox · Başlanğıc: 2026 · Offline"), 13, UiTheme.Muted, false, GravityFlags.Center);
        }

        void LoadSlot(int id)
        {
            try
            {
                var st = Saves.Load(id);
                if (st == null) { Toast("Yadda saxlama tapılmadı."); return; }
                StartSession(new GameSession(st), id);
                Toast("Oyun yükləndi: " + Loc.Date(st.Day));
            }
            catch (Exception e)
            {
                Log.Error("WorldDominion", e.ToString());
                Dialogs.Message("Xəta", "Yadda saxlanılmış oyunu yükləmək mümkün olmadı.");
            }
        }

        public void ShowCountrySelect()
        {
            var page = NewScreen();
            var header = Ui.HBox(page, 0);
            Ui.Button(header, "Geri", ShowMainMenu);
            Ui.Label(header, Ui.B("Ölkə seçin"), 20, null, false, GravityFlags.CenterVertical, 1);
            Ui.Text(page, "Siz seçdiyiniz ölkənin Prezidenti və Ali Baş Komandanısınız. Digər ölkələr müstəqil AI tərəfindən idarə olunur.", 13, UiTheme.Muted);
            var search = new EditText(this) { Hint = "Axtarış..." };
            search.SetTextColor(UiTheme.Text);
            search.SetHintTextColor(UiTheme.Muted);
            search.SetSingleLine(true);
            search.Background = Ui.Rounded(UiTheme.PanelAlt, 8);
            search.SetPadding(Ui.Dp(12), Ui.Dp(12), Ui.Dp(12), Ui.Dp(12));
            Ui.Add(page, search, 8);
            ScrollView scroll;
            var content = ScrollArea(page, out scroll);

            Action<string> fill = q =>
            {
                content.RemoveAllViews();
                string qq = (q ?? "").Trim().ToLowerInvariant();
                foreach (var d in WorldCountries.All)
                {
                    if (qq.Length > 0 && !d.Name.ToLowerInvariant().Contains(qq) && !d.Region.ToLowerInvariant().Contains(qq)) continue;
                    var def = d;
                    var row = Ui.VBox(content, 12, UiTheme.Panel, 6);
                    row.Clickable = true;
                    row.Click += (s, e) => ConfirmCountry(def);
                    Ui.Label(row, Ui.B(d.Name) + " &nbsp;" + Ui.C(d.Region + " · " + d.PopulationMillions.ToString("0.#") + " mln · inkişaf " + d.Development, UiTheme.HexMuted), 15);
                }
            };
            search.TextChanged += (s, e) => fill(search.Text);
            fill("");
        }

        void ConfirmCountry(CountryDefinition def)
        {
            Dialogs.Confirm(def.Name + "\n\nRegion: " + def.Region + "\nƏhali: " + def.PopulationMillions.ToString("0.#") +
                " mln\nİnkişaf səviyyəsi: " + def.Development + "/100\nİdarəetmənin açıqlığı: " + def.Democracy + "/100\n\nBu ölkə ilə oyuna başlanılsın?",
                "Başla", () =>
                {
                    long seed = DateTime.UtcNow.Ticks ^ ((long)def.Code.GetHashCode() * 7919L);
                    StartSession(GameSession.NewGame(def.Code, seed), 0);
                    Autosave();
                }, "Yeni oyun");
        }

        public void ShowLoad()
        {
            var page = NewScreen();
            var header = Ui.HBox(page, 0);
            Ui.Button(header, "Geri", ShowMainMenu);
            Ui.Label(header, Ui.B("Yadda saxlanılmış oyunlar"), 20, null, false, GravityFlags.CenterVertical, 1);
            ScrollView scroll;
            var content = ScrollArea(page, out scroll);
            var slots = Saves != null ? Saves.List() : new List<SaveSlotRow>();
            if (slots.Count == 0) Ui.Text(content, "Yadda saxlanılmış oyun yoxdur.", 15, UiTheme.Muted);
            foreach (var s in slots)
            {
                var slot = s;
                var def = WorldCountries.Find(s.CountryCode);
                var box = Ui.VBox(content, 14, UiTheme.Panel, 10);
                Ui.Label(box, Ui.B(s.Name), 15);
                Ui.Label(box, Ui.Esc((def != null ? def.Name : s.CountryCode) + " · " + Loc.Date(s.Day) + " · həftə " + s.Turn) +
                    (s.GameOver ? Ui.C(" · oyun bitib", UiTheme.HexRed) : "") + "<br>" +
                    Ui.C(new DateTime(s.SavedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm"), UiTheme.HexMuted), 13);
                var row = Ui.Row(box);
                Ui.RowButton(row, "Yüklə", () => LoadSlot(slot.Id), UiTheme.BlueDark);
                Ui.RowButton(row, "Sil", () => Dialogs.Confirm("«" + slot.Name + "» silinsin?", "Sil", () => { Saves.Delete(slot.Id); ShowLoad(); }), UiTheme.RedDark);
            }
        }

        // ------------------------------------------------------------ oyun

        public void StartSession(GameSession s, int slotId)
        {
            Session = s;
            CurrentSlotId = slotId;
            var page = NewScreen(12);
            _game = new GameScreen(this, s);
            _game.Build(page);
        }

        public void Autosave()
        {
            if (Session == null || Saves == null) return;
            try
            {
                Session.World.SyncRng();
                Saves.Save(Session.State, SaveStore.AutosaveName, 0, true);
            }
            catch (Exception e) { Log.Error("WorldDominion", "Autosave: " + e); }
        }

        public bool SaveManual(string name, int slotId)
        {
            if (Session == null || Saves == null) return false;
            try
            {
                Session.World.SyncRng();
                CurrentSlotId = Saves.Save(Session.State, name, slotId, false);
                return true;
            }
            catch (Exception e) { Log.Error("WorldDominion", "Save: " + e); return false; }
        }

        public void Toast(string text)
        {
            global::Android.Widget.Toast.MakeText(this, text, ToastLength.Long).Show();
        }
    }
}
