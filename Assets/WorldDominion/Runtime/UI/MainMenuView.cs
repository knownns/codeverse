using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Runtime.UI
{
    /// <summary>Ana menyu, ölkə seçimi və yüklənmə ekranları.</summary>
    public class MainMenuView
    {
        readonly AppController _app;
        public MainMenuView(AppController app) { _app = app; }

        public void Build(RectTransform page)
        {
            var v = UIKit.VList(page, 24, 56);
            UIKit.Stretch(v.GetComponent<RectTransform>());
            v.childAlignment = TextAnchor.MiddleCenter;

            UIKit.Spacer(v.transform, 120);
            UIKit.Label(v.transform, "WORLD DOMINION", 82, Theme.Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Label(v.transform, "Daxili Təhlükəsizlik və Hərbi Böhran Sistemi", Theme.FontHeader, Theme.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            var line = UIKit.Panel(v.transform, Theme.GoldDark, true, "Line");
            UIKit.Layout(line, 4, 4);
            UIKit.Spacer(v.transform, 60);

            UIKit.Button(v.transform, "Yeni oyun", () => ShowCountrySelect(), Theme.GoldDark, Theme.FontHeader, 120);

            List<Persistence.SaveSlotRow> slots = null;
            try { if (_app.Saves != null) slots = _app.Saves.ListSlots(); } catch (Exception e) { Debug.LogError(e); }
            if (slots != null && slots.Count > 0)
            {
                var last = slots[0];
                var def = WorldCountries.Find(last.CountryCode);
                UIKit.Button(v.transform, "Davam et — " + (def != null ? def.Name : last.CountryCode) + ", " + Loc.Date(last.Day),
                    () => LoadSlot(last.Id), Theme.BlueDark, Theme.FontBody, 110);
                UIKit.Button(v.transform, "Yadda saxlanılmış oyunlar", () => ShowLoad(), Theme.PanelHi, Theme.FontBody, 110);
            }
            if (_app.Saves == null)
                UIKit.Label(v.transform, "Diqqət: yerli verilənlər bazası açılmadı, yadda saxlama mümkün deyil.", Theme.FontSmall, Theme.Red, FontStyle.Normal, TextAnchor.MiddleCenter);

            UIKit.Spacer(v.transform, 40);
            UIKit.Label(v.transform, "Sandbox rejimi · Başlanğıc: 2026 · Offline", Theme.FontSmall, Theme.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            UIKit.Label(v.transform, "Versiya " + Application.version, Theme.FontSmall, Theme.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        void LoadSlot(int id)
        {
            try
            {
                var state = _app.Saves.Load(id);
                if (state == null) { _app.Modals.Toast("Yadda saxlama tapılmadı."); return; }
                _app.StartSession(new GameSession(state), id);
                _app.Modals.Toast("Oyun yükləndi: " + Loc.Date(state.Day));
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                _app.Modals.Message("Xəta", "Yadda saxlanılmış oyunu yükləmək mümkün olmadı.");
            }
        }

        // ------------------------------------------------------------ ölkə seçimi

        public void ShowCountrySelect()
        {
            var page = _app.NewScreen();
            var v = UIKit.VList(page, 16, 28);
            UIKit.Stretch(v.GetComponent<RectTransform>());

            var header = UIKit.HRow(v.transform, 16);
            UIKit.Button(header.transform, "Geri", () => _app.ShowMainMenu(), Theme.PanelHi, Theme.FontBody, 88);
            var title = UIKit.Label(header.transform, "Ölkə seçin", Theme.FontTitle, Theme.Text, FontStyle.Bold);
            UIKit.Layout(title, -1, -1, 1);

            UIKit.Label(v.transform, "Siz seçdiyiniz ölkənin Prezidenti və Ali Baş Komandanısınız. Digər ölkələr müstəqil AI tərəfindən idarə olunur.", Theme.FontSmall + 2, Theme.Muted);

            var fieldBg = UIKit.Panel(v.transform, Theme.PanelAlt, true, "Search");
            UIKit.Layout(fieldBg, 96, 96);
            var input = fieldBg.gameObject.AddComponent<InputField>();
            var textRt = UIKit.Rect("Text", fieldBg.transform);
            textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(24, 8); textRt.offsetMax = new Vector2(-24, -8);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = UIKit.Font; text.fontSize = Theme.FontBody; text.color = Theme.Text; text.alignment = TextAnchor.MiddleLeft; text.supportRichText = false;
            var phRt = UIKit.Rect("Placeholder", fieldBg.transform);
            phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(24, 8); phRt.offsetMax = new Vector2(-24, -8);
            var ph = phRt.gameObject.AddComponent<Text>();
            ph.font = UIKit.Font; ph.fontSize = Theme.FontBody; ph.color = Theme.Muted; ph.alignment = TextAnchor.MiddleLeft; ph.text = "Axtarış...";
            input.textComponent = text;
            input.placeholder = ph;

            RectTransform content;
            var sr = UIKit.Scroll(v.transform, out content, false, 10, 0);
            UIKit.Layout(sr, 300, -1, 1, 1);

            Action<string> fill = q =>
            {
                UIKit.Clear(content);
                string qq = (q ?? "").Trim().ToLowerInvariant();
                foreach (var d in WorldCountries.All)
                {
                    if (qq.Length > 0 && !d.Name.ToLowerInvariant().Contains(qq) && !d.Region.ToLowerInvariant().Contains(qq)) continue;
                    var def = d;
                    var b = UIKit.Button(content, "", () => ConfirmCountry(def), Theme.Panel, Theme.FontBody, 104);
                    var lbl = b.GetComponentInChildren<Text>();
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.fontStyle = FontStyle.Normal;
                    lbl.text = "<b>" + d.Name + "</b>   " + UIKit.Colorize(d.Region + " · " + d.PopulationMillions.ToString("0.#") + " mln · inkişaf " + d.Development, Theme.Muted);
                }
            };
            input.onValueChanged.AddListener(q => fill(q));
            fill("");
        }

        void ConfirmCountry(CountryDefinition def)
        {
            _app.Modals.Confirm(def.Name + "\n\nRegion: " + def.Region + "\nƏhali: " + def.PopulationMillions.ToString("0.#") +
                " mln\nİnkişaf səviyyəsi: " + def.Development + "/100\nİdarəetmənin açıqlığı: " + def.Democracy + "/100\n\nBu ölkə ilə oyuna başlanılsın?",
                "Başla", () =>
                {
                    long seed = DateTime.UtcNow.Ticks ^ (long)def.Code.GetHashCode() * 7919L;
                    var session = GameSession.NewGame(def.Code, seed);
                    _app.StartSession(session, 0);
                    _app.Autosave();
                }, "Yeni oyun");
        }

        // ------------------------------------------------------------ yükləmə

        public void ShowLoad()
        {
            var page = _app.NewScreen();
            var v = UIKit.VList(page, 16, 28);
            UIKit.Stretch(v.GetComponent<RectTransform>());
            var header = UIKit.HRow(v.transform, 16);
            UIKit.Button(header.transform, "Geri", () => _app.ShowMainMenu(), Theme.PanelHi, Theme.FontBody, 88);
            var title = UIKit.Label(header.transform, "Yadda saxlanılmış oyunlar", Theme.FontTitle, Theme.Text, FontStyle.Bold);
            UIKit.Layout(title, -1, -1, 1);

            RectTransform content;
            var sr = UIKit.Scroll(v.transform, out content, false, 12, 0);
            UIKit.Layout(sr, 300, -1, 1, 1);

            var slots = _app.Saves != null ? _app.Saves.ListSlots() : new List<Persistence.SaveSlotRow>();
            if (slots.Count == 0) UIKit.Label(content, "Yadda saxlanılmış oyun yoxdur.", Theme.FontBody, Theme.Muted);
            foreach (var s in slots)
            {
                var slot = s;
                var def = WorldCountries.Find(s.CountryCode);
                var box = UIKit.VList(content, 10, 22, Theme.Panel, "Slot");
                UIKit.Label(box.transform, "<b>" + s.Name + "</b>", Theme.FontBody);
                UIKit.Label(box.transform, (def != null ? def.Name : s.CountryCode) + " · " + Loc.Date(s.Day) + " · həftə " + s.Turn +
                    (s.GameOver ? UIKit.Colorize(" · oyun bitib", Theme.Red) : "") + "\n" +
                    UIKit.Colorize(new DateTime(s.SavedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm"), Theme.Muted), Theme.FontSmall);
                var row = UIKit.HRow(box.transform, 14);
                UIKit.Flex(UIKit.Button(row.transform, "Yüklə", () => LoadSlot(slot.Id), Theme.BlueDark));
                UIKit.Flex(UIKit.Button(row.transform, "Sil", () => _app.Modals.Confirm("«" + slot.Name + "» silinsin?", "Sil", () =>
                {
                    _app.Saves.Delete(slot.Id);
                    ShowLoad();
                }), Theme.RedDark));
            }
        }
    }
}
