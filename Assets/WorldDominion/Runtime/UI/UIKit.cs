using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WorldDominion.Runtime.UI
{
    /// <summary>Qaranlıq premium strategiya üslubunun rəng palitrası.</summary>
    public static class Theme
    {
        public static readonly Color Background = Hex("0B0F14");
        public static readonly Color Panel = Hex("141A22");
        public static readonly Color PanelAlt = Hex("1B2330");
        public static readonly Color PanelHi = Hex("243042");
        public static readonly Color Border = Hex("2C3A4E");
        public static readonly Color Text = Hex("E6EDF3");
        public static readonly Color Muted = Hex("8B98A9");
        public static readonly Color Gold = Hex("C9A227");
        public static readonly Color GoldDark = Hex("6E5A17");
        public static readonly Color Red = Hex("D9534F");
        public static readonly Color RedDark = Hex("5A1F1E");
        public static readonly Color Green = Hex("3FB950");
        public static readonly Color GreenDark = Hex("1D4A27");
        public static readonly Color Blue = Hex("4A90D9");
        public static readonly Color BlueDark = Hex("1C3554");
        public static readonly Color Overlay = new Color(0, 0, 0, 0.78f);

        public static Color Hex(string hex)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#" + hex, out c);
            return c;
        }

        public static Color ForValue(float v)
        {
            if (v >= 60) return Green;
            if (v >= 35) return Gold;
            return Red;
        }

        public const int FontTitle = 44;
        public const int FontHeader = 36;
        public const int FontBody = 30;
        public const int FontSmall = 25;
    }

    /// <summary>Koddan uGUI elementləri yaradan köməkçi.</summary>
    public static class UIKit
    {
        static Font _font;
        static Sprite _rounded;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Roboto", 32);
                }
                return _font;
            }
        }

        /// <summary>9-slice yuvarlaq künclü sprite (prosedural).</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int size = 48, radius = 14;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                        float dy = Mathf.Max(0, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(radius - d + 0.5f);
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                _rounded = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
                return _rounded;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                UnityEngine.Object.Destroy(c);
            }
        }

        public static LayoutElement Layout(Component c, float minH = -1, float prefH = -1, float flexW = -1, float flexH = -1, float prefW = -1, float minW = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.minHeight = minH;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            le.preferredWidth = prefW;
            le.minWidth = minW;
            return le;
        }

        public static Image Panel(Transform parent, Color color, bool rounded = true, string name = "Panel")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (rounded) { img.sprite = Rounded; img.type = Image.Type.Sliced; }
            return img;
        }

        public static VerticalLayoutGroup VList(Transform parent, float spacing = 12, int padding = 0, Color? bg = null, string name = "VList")
        {
            Transform t;
            if (bg.HasValue) t = Panel(parent, bg.Value, true, name).transform;
            else t = Rect(name, parent);
            var v = t.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HRow(Transform parent, float spacing = 12, int padding = 0, Color? bg = null, string name = "HRow")
        {
            Transform t;
            if (bg.HasValue) t = Panel(parent, bg.Value, true, name).transform;
            else t = Rect(name, parent);
            var h = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            h.childAlignment = TextAnchor.MiddleLeft;
            return h;
        }

        public static Text Label(Transform parent, string text, int size = Theme.FontBody, Color? color = null,
            FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect("Text", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color ?? Theme.Text;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.lineSpacing = 1.05f;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string text, UnityAction onClick, Color? bg = null,
            int fontSize = Theme.FontBody, float minHeight = 88, Color? textColor = null)
        {
            var img = Panel(parent, bg ?? Theme.PanelHi, true, "Button");
            var btn = img.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);
            var h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(28, 28, 16, 16);
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            Label(img.transform, text, fontSize, textColor ?? Theme.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            Layout(img, minHeight);
            return btn;
        }

        public static Button Flex(Button b, float flex = 1)
        {
            var le = b.GetComponent<LayoutElement>();
            le.flexibleWidth = flex;
            return b;
        }

        public static ScrollRect Scroll(Transform parent, out RectTransform content, bool horizontal = false, float spacing = 14, int padding = 0)
        {
            var root = Rect("Scroll", parent);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = horizontal;
            sr.vertical = !horizontal;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40;
            sr.decelerationRate = 0.12f;

            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.003f); // sürüşdürmə hadisələrini tutmaq üçün
            sr.viewport = viewport;

            content = Rect("Content", viewport);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            if (horizontal)
            {
                content.anchorMin = new Vector2(0, 0);
                content.anchorMax = new Vector2(0, 1);
                content.pivot = new Vector2(0, 0.5f);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
                var h = content.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = spacing;
                h.padding = new RectOffset(padding, padding, padding, padding);
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = true;
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            else
            {
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = new Vector2(1, 1);
                content.pivot = new Vector2(0.5f, 1);
                content.offsetMin = Vector2.zero;
                content.offsetMax = Vector2.zero;
                var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
                v.spacing = spacing;
                v.padding = new RectOffset(padding, padding, padding, padding + 40);
                v.childControlWidth = true;
                v.childControlHeight = true;
                v.childForceExpandWidth = true;
                v.childForceExpandHeight = false;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            sr.content = content;
            return sr;
        }

        /// <summary>Göstərici zolağı (0-100).</summary>
        public static void Bar(Transform parent, float value, Color fill, float height = 12)
        {
            var bg = Panel(parent, Theme.Background, true, "Bar");
            Layout(bg, height, height);
            var f = Panel(bg.transform, fill, true, "Fill");
            var rt = f.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(value / 100f), 1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Image Divider(Transform parent)
        {
            var d = Panel(parent, Theme.Border, false, "Divider");
            Layout(d, 2, 2);
            return d;
        }

        public static void Spacer(Transform parent, float h)
        {
            var r = Rect("Spacer", parent);
            Layout(r, h, h);
        }

        public static string Colorize(string s, Color c)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>";
        }
    }
}
