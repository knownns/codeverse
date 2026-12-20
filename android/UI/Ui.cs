using System;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Util;
using Android.Views;
using Android.Widget;

namespace WorldDominion.Android.UI
{
    /// <summary>Qaranlıq premium strategiya üslubunun rəngləri.</summary>
    public static class Theme
    {
        public static readonly Color Background = Color.ParseColor("#0B0F14");
        public static readonly Color Panel = Color.ParseColor("#141A22");
        public static readonly Color PanelAlt = Color.ParseColor("#1B2330");
        public static readonly Color PanelHi = Color.ParseColor("#243042");
        public static readonly Color Border = Color.ParseColor("#2C3A4E");
        public static readonly Color Text = Color.ParseColor("#E6EDF3");
        public static readonly Color Muted = Color.ParseColor("#8B98A9");
        public static readonly Color Gold = Color.ParseColor("#C9A227");
        public static readonly Color GoldDark = Color.ParseColor("#6E5A17");
        public static readonly Color Red = Color.ParseColor("#D9534F");
        public static readonly Color RedDark = Color.ParseColor("#5A1F1E");
        public static readonly Color Green = Color.ParseColor("#3FB950");
        public static readonly Color GreenDark = Color.ParseColor("#1D4A27");
        public static readonly Color Blue = Color.ParseColor("#4A90D9");
        public static readonly Color BlueDark = Color.ParseColor("#1C3554");

        public const string HexMuted = "#8B98A9";
        public const string HexGold = "#C9A227";
        public const string HexRed = "#D9534F";
        public const string HexGreen = "#3FB950";

        public static Color ForValue(float v)
        {
            if (v >= 60) return Green;
            if (v >= 35) return Gold;
            return Red;
        }

        public static string HexForValue(float v)
        {
            if (v >= 60) return HexGreen;
            if (v >= 35) return HexGold;
            return HexRed;
        }
    }

    /// <summary>Android View-larını koddan qurmaq üçün köməkçi.</summary>
    public class Ui
    {
        public readonly Context Ctx;
        public Ui(Context ctx) { Ctx = ctx; }

        public int Dp(float dp)
        {
            return (int)TypedValue.ApplyDimension(ComplexUnitType.Dip, dp, Ctx.Resources.DisplayMetrics);
        }

        public static string Esc(string s) { return TextUtils.HtmlEncode(s ?? ""); }

        public static string C(string text, string hex) { return "<font color='" + hex + "'>" + Esc(text) + "</font>"; }

        public static string B(string text) { return "<b>" + Esc(text) + "</b>"; }

        public GradientDrawable Rounded(Color c, float radiusDp = 10)
        {
            var g = new GradientDrawable();
            g.SetColor(c.ToArgb());
            g.SetCornerRadius(Dp(radiusDp));
            return g;
        }

        public LinearLayout VBox(ViewGroup parent, int padDp = 0, Color? bg = null, int marginTopDp = 0)
        {
            var l = new LinearLayout(Ctx) { Orientation = Orientation.Vertical };
            l.SetPadding(Dp(padDp), Dp(padDp), Dp(padDp), Dp(padDp));
            if (bg.HasValue) l.Background = Rounded(bg.Value);
            if (parent != null) Add(parent, l, marginTopDp);
            return l;
        }

        public LinearLayout HBox(ViewGroup parent, int marginTopDp = 6)
        {
            var l = new LinearLayout(Ctx) { Orientation = Orientation.Horizontal };
            l.SetGravity(GravityFlags.CenterVertical);
            if (parent != null) Add(parent, l, marginTopDp);
            return l;
        }

        public void Add(ViewGroup parent, View v, int marginTopDp = 6, float weight = 0)
        {
            if (parent is LinearLayout ll && ll.Orientation == Orientation.Horizontal)
            {
                var lp = new LinearLayout.LayoutParams(weight > 0 ? 0 : ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent, weight);
                lp.LeftMargin = ll.ChildCount > 0 ? Dp(6) : 0;
                parent.AddView(v, lp);
            }
            else
            {
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                lp.TopMargin = Dp(marginTopDp);
                parent.AddView(v, lp);
            }
        }

        public TextView Label(ViewGroup parent, string html, float sp = 15, Color? color = null, bool bold = false, GravityFlags gravity = GravityFlags.Start, float weight = 0)
        {
            var t = new TextView(Ctx);
            t.TextFormatted = Html.FromHtml(html ?? "", FromHtmlOptions.ModeLegacy);
            t.SetTextSize(ComplexUnitType.Sp, sp);
            t.SetTextColor(color ?? Theme.Text);
            t.Gravity = gravity;
            t.SetLineSpacing(0, 1.12f);
            if (bold) t.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
            if (parent != null) Add(parent, t, 4, weight);
            return t;
        }

        public TextView Text(ViewGroup parent, string plain, float sp = 15, Color? color = null, bool bold = false)
        {
            return Label(parent, Esc(plain), sp, color, bold);
        }

        public Button Button(ViewGroup parent, string text, Action onClick, Color? bg = null, float sp = 15, float weight = 0, int minHeightDp = 48)
        {
            var b = new Button(Ctx);
            b.SetAllCaps(false);
            b.Text = text;
            b.SetTextSize(ComplexUnitType.Sp, sp);
            b.SetTextColor(Theme.Text);
            b.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
            b.Background = Rounded(bg ?? Theme.PanelHi, 8);
            b.SetPadding(Dp(14), Dp(8), Dp(14), Dp(8));
            b.SetMinHeight(Dp(minHeightDp));
            b.SetMinimumHeight(Dp(minHeightDp));
            b.StateListAnimator = null;
            b.Click += (s, e) =>
            {
                try { onClick?.Invoke(); }
                catch (Exception ex) { Log.Error("WorldDominion", ex.ToString()); Toast.MakeText(Ctx, "Xəta: " + ex.Message, ToastLength.Long).Show(); }
            };
            if (parent != null) Add(parent, b, 6, weight);
            return b;
        }

        /// <summary>Bərabər genişlikli düymələr sırası.</summary>
        public LinearLayout Row(ViewGroup parent) { return HBox(parent, 6); }

        public Button RowButton(LinearLayout row, string text, Action a, Color? bg = null)
        {
            return Button(row, text, a, bg, 13.5f, 1);
        }

        public void Bar(ViewGroup parent, float value, Color fill, int heightDp = 6)
        {
            var bg = new FrameLayout(Ctx);
            bg.Background = Rounded(Theme.Background, 3);
            var f = new View(Ctx);
            f.Background = Rounded(fill, 3);
            bg.AddView(f, new FrameLayout.LayoutParams(0, Dp(heightDp)));
            var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(heightDp));
            lp.TopMargin = Dp(3);
            parent.AddView(bg, lp);
            float frac = Math.Max(0, Math.Min(1, value / 100f));
            bg.Post(() =>
            {
                var p = f.LayoutParameters;
                p.Width = (int)(bg.Width * frac);
                f.LayoutParameters = p;
            });
        }

        public void Divider(ViewGroup parent)
        {
            var d = new View(Ctx);
            d.SetBackgroundColor(Theme.Border);
            var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Math.Max(1, Dp(1)));
            lp.TopMargin = Dp(6);
            lp.BottomMargin = Dp(2);
            parent.AddView(d, lp);
        }

        public ImageView Image(ViewGroup parent, Bitmap bmp, int sizeDp)
        {
            var iv = new ImageView(Ctx);
            iv.SetImageBitmap(bmp);
            iv.SetScaleType(ImageView.ScaleType.FitCenter);
            var lp = new LinearLayout.LayoutParams(Dp(sizeDp), Dp(sizeDp));
            lp.RightMargin = Dp(12);
            parent.AddView(iv, lp);
            return iv;
        }
    }
}
