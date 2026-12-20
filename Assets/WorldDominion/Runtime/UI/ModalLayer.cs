using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Runtime.UI
{
    /// <summary>Modal pəncərələr: qərar, təsdiq, seçim, mətn daxil etmə və qısa bildirişlər.</summary>
    public class ModalLayer
    {
        readonly RectTransform _root;
        readonly List<GameObject> _stack = new List<GameObject>();
        GameObject _toast;

        public ModalLayer(RectTransform root) { _root = root; }

        public bool IsOpen { get { return _stack.Count > 0; } }

        public bool CloseTop()
        {
            if (_stack.Count == 0) return false;
            var go = _stack[_stack.Count - 1];
            _stack.RemoveAt(_stack.Count - 1);
            if (go != null) UnityEngine.Object.Destroy(go);
            return true;
        }

        public void CloseAll() { while (CloseTop()) { } }

        /// <summary>Əsas modal karkası: qaranlıq fon, mərkəzdə sürüşdürülə bilən panel.</summary>
        public RectTransform Open(string title, Color accent, out RectTransform footer)
        {
            var overlay = UIKit.Panel(_root, Theme.Overlay, false, "Modal");
            UIKit.Stretch(overlay.rectTransform);
            _stack.Add(overlay.gameObject);

            var card = UIKit.Panel(overlay.transform, Theme.Panel, true, "Card");
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0.03f, 0.06f);
            rt.anchorMax = new Vector2(0.97f, 0.94f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(32, 32, 32, 32);
            v.spacing = 18;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            var strip = UIKit.Panel(card.transform, accent, true, "Accent");
            UIKit.Layout(strip, 8, 8);
            UIKit.Label(card.transform, title, Theme.FontTitle, Theme.Text, FontStyle.Bold);

            RectTransform content;
            var sr = UIKit.Scroll(card.transform, out content, false, 14, 0);
            UIKit.Layout(sr, 200, -1, 1, 1);

            footer = UIKit.VList(card.transform, 12, 0, null, "Footer").GetComponent<RectTransform>();
            return content;
        }

        public void Message(string title, string text, Action onClose = null)
        {
            RectTransform footer;
            var body = Open(title, Theme.Blue, out footer);
            UIKit.Label(body, text, Theme.FontBody, Theme.Text);
            UIKit.Button(footer, "Bağla", () => { CloseTop(); if (onClose != null) onClose(); }, Theme.PanelHi);
        }

        public void Confirm(string text, string okLabel, Action onOk, string title = "Təsdiq")
        {
            RectTransform footer;
            var body = Open(title, Theme.Gold, out footer);
            UIKit.Label(body, text, Theme.FontBody, Theme.Text);
            var row = UIKit.HRow(footer, 16);
            UIKit.Flex(UIKit.Button(row.transform, "Ləğv et", () => CloseTop(), Theme.PanelHi));
            UIKit.Flex(UIKit.Button(row.transform, okLabel, () => { CloseTop(); onOk(); }, Theme.GoldDark));
        }

        public void Choose(string title, IList<string> options, Action<int> onPick, IList<string> hints = null)
        {
            RectTransform footer;
            var body = Open(title, Theme.Blue, out footer);
            for (int i = 0; i < options.Count; i++)
            {
                int idx = i;
                UIKit.Button(body, options[i], () => { CloseTop(); onPick(idx); }, Theme.PanelAlt, Theme.FontBody, 84);
                if (hints != null && i < hints.Count && !string.IsNullOrEmpty(hints[i]))
                    UIKit.Label(body, hints[i], Theme.FontSmall, Theme.Muted);
            }
            UIKit.Button(footer, "Ləğv et", () => CloseTop(), Theme.PanelHi);
        }

        public void PickPerson(string title, IList<Person> persons, World w, Action<Person> onPick)
        {
            RectTransform footer;
            var body = Open(title, Theme.Gold, out footer);
            if (persons.Count == 0) UIKit.Label(body, "Uyğun namizəd yoxdur.", Theme.FontBody, Theme.Muted);
            foreach (var p in persons)
            {
                var person = p;
                var btn = UIKit.Button(body, "", () => { CloseTop(); onPick(person); }, Theme.PanelAlt, Theme.FontBody, 120);
                UIKit.Clear(btn.transform);
                var h = btn.GetComponent<HorizontalLayoutGroup>();
                h.childAlignment = TextAnchor.MiddleLeft;
                h.childForceExpandWidth = false;
                h.spacing = 20;
                var img = UIKit.Rect("Portrait", btn.transform).gameObject.AddComponent<RawImage>();
                img.texture = PortraitFactory.Get(person);
                UIKit.Layout(img, 96, 96, 0, -1, 96, 96);
                var t = UIKit.Label(btn.transform, "<b>" + w.TitleOf(person) + "</b>\n" +
                    UIKit.Colorize(Loc.Name(person.Position) + " · təcrübə " + person.Experience + " · liderlik " + person.Leadership, Theme.Muted),
                    Theme.FontSmall + 2);
                UIKit.Layout(t, -1, -1, 1);
            }
            UIKit.Button(footer, "Ləğv et", () => CloseTop(), Theme.PanelHi);
        }

        public void Prompt(string title, string initial, string okLabel, Action<string> onOk)
        {
            RectTransform footer;
            var body = Open(title, Theme.Gold, out footer);
            var fieldBg = UIKit.Panel(body, Theme.Background, true, "Input");
            UIKit.Layout(fieldBg, 96, 96);
            var input = fieldBg.gameObject.AddComponent<InputField>();
            var textRt = UIKit.Rect("Text", fieldBg.transform);
            textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(24, 8); textRt.offsetMax = new Vector2(-24, -8);
            var text = textRt.gameObject.AddComponent<Text>();
            text.font = UIKit.Font; text.fontSize = Theme.FontBody; text.color = Theme.Text;
            text.alignment = TextAnchor.MiddleLeft; text.supportRichText = false;
            input.textComponent = text;
            input.characterLimit = 40;
            input.text = initial;
            var row = UIKit.HRow(footer, 16);
            UIKit.Flex(UIKit.Button(row.transform, "Ləğv et", () => CloseTop(), Theme.PanelHi));
            UIKit.Flex(UIKit.Button(row.transform, okLabel, () =>
            {
                string v = string.IsNullOrEmpty(input.text) ? initial : input.text.Trim();
                CloseTop();
                onOk(v);
            }, Theme.GoldDark));
        }

        public void Toast(string text, float seconds = 2.4f)
        {
            if (_toast != null) UnityEngine.Object.Destroy(_toast);
            var p = UIKit.Panel(_root, Theme.PanelHi, true, "Toast");
            _toast = p.gameObject;
            var rt = p.rectTransform;
            rt.anchorMin = new Vector2(0.06f, 0.02f);
            rt.anchorMax = new Vector2(0.94f, 0.02f);
            rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(0, 110);
            var t = UIKit.Label(p.transform, text, Theme.FontSmall + 2, Theme.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(20, 6);
            t.rectTransform.offsetMax = new Vector2(-20, -6);
            var app = Runtime.AppController.Instance;
            if (app != null) app.StartCoroutine(HideLater(p.gameObject, seconds));
        }

        IEnumerator HideLater(GameObject go, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (go != null) UnityEngine.Object.Destroy(go);
        }

        /// <summary>Hadisənin qərar pəncərəsi: səbəblər, iştirakçılar, risklər və nəticələr.</summary>
        public void ShowEvent(GameEvent e, GameSession s, Action onResolved)
        {
            bool critical = e.Kind == EventKind.CoupAttempt;
            RectTransform footer;
            var body = Open(e.Title, critical ? Theme.Red : Theme.Gold, out footer);
            UIKit.Label(body, UIKit.Colorize(Loc.Date(e.Day), Theme.Muted), Theme.FontSmall);
            UIKit.Label(body, e.Description, Theme.FontBody);

            if (e.Causes.Count > 0)
            {
                UIKit.Label(body, "Səbəblər", Theme.FontHeader - 4, Theme.Gold, FontStyle.Bold);
                foreach (var c in e.Causes) UIKit.Label(body, "• " + c, Theme.FontSmall + 2, Theme.Text);
            }
            if (e.ParticipantIds.Count > 0)
            {
                UIKit.Label(body, "İştirakçılar", Theme.FontHeader - 4, Theme.Gold, FontStyle.Bold);
                foreach (var id in e.ParticipantIds)
                {
                    var p = s.World.Person(id);
                    if (p != null) UIKit.Label(body, "• " + s.World.TitleOf(p) + UIKit.Colorize(" — " + Loc.Name(p.Position), Theme.Muted), Theme.FontSmall + 2);
                }
            }
            if (e.Risks.Count > 0)
            {
                UIKit.Label(body, "Risklər", Theme.FontHeader - 4, Theme.Red, FontStyle.Bold);
                foreach (var r in e.Risks) UIKit.Label(body, "• " + r, Theme.FontSmall + 2, Theme.Text);
            }

            UIKit.Label(body, "Qərar variantları", Theme.FontHeader - 4, Theme.Gold, FontStyle.Bold);
            for (int i = 0; i < e.Options.Count; i++)
            {
                int idx = i;
                var o = e.Options[i];
                var box = UIKit.VList(body, 8, 18, Theme.PanelAlt, "Option");
                UIKit.Button(box.transform, o.Label, () =>
                {
                    CloseTop();
                    s.Choose(e, idx);
                    if (onResolved != null) onResolved();
                }, critical && i == 0 ? Theme.RedDark : Theme.BlueDark, Theme.FontBody, 84);
                if (!string.IsNullOrEmpty(o.Hint)) UIKit.Label(box.transform, o.Hint, Theme.FontSmall, Theme.Muted);
                if (o.Effects.Count > 0)
                {
                    var parts = new List<string>();
                    foreach (var fx in o.Effects)
                    {
                        string txt = Loc.Short(fx.Indicator) + " " + Loc.Signed(fx.Delta);
                        if (fx.DelayTurns > 0 || fx.Duration > 1) txt += " (uzunmüddətli)";
                        parts.Add(UIKit.Colorize(txt, fx.Delta >= 0 ? Theme.Green : Theme.Red));
                    }
                    UIKit.Label(box.transform, string.Join("   ", parts.ToArray()), Theme.FontSmall);
                }
            }
            if (!critical) UIKit.Button(footer, "Sonra qərar ver", () => CloseTop(), Theme.PanelHi);
        }
    }
}
