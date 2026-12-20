using System;
using System.Collections.Generic;
using Android.Graphics;
using WorldDominion.Core.Model;

namespace WorldDominion.Android.UI
{
    /// <summary>Şəxsin prosedural portreti (deterministik, toxumdan).</summary>
    public static class Portraits
    {
        struct C
        {
            public float r, g, b;
            public C(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
            public static readonly C White = new C(1, 1, 1);
            public static readonly C Black = new C(0, 0, 0);
            public static C operator *(C c, float f) { return new C(c.r * f, c.g * f, c.b * f); }
            public static C operator +(C a, C b) { return new C(a.r + b.r, a.g + b.g, a.b + b.b); }
            public static C Lerp(C a, C b, float t) { return new C(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t); }
            static int B(float v) { return (int)(Math.Max(0, Math.Min(1, v)) * 255); }
            public int Argb() { return unchecked((int)0xFF000000) | (B(r) << 16) | (B(g) << 8) | B(b); }
        }

        const int Size = 96;
        static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();

        static readonly C[] Skins =
        {
            new C(0.96f, 0.82f, 0.70f), new C(0.89f, 0.72f, 0.58f), new C(0.78f, 0.60f, 0.45f),
            new C(0.63f, 0.46f, 0.33f), new C(0.47f, 0.33f, 0.23f), new C(0.33f, 0.23f, 0.16f)
        };

        static readonly C[] Hair =
        {
            new C(0.10f, 0.08f, 0.07f), new C(0.25f, 0.18f, 0.12f), new C(0.45f, 0.33f, 0.20f),
            new C(0.55f, 0.55f, 0.55f), new C(0.80f, 0.80f, 0.80f), new C(0.65f, 0.45f, 0.25f)
        };

        public static Bitmap Get(Person p)
        {
            string key = p.PortraitSeed + "_" + (int)p.Category + "_" + (int)p.Rank + "_" + (int)p.Status;
            Bitmap tex;
            if (Cache.TryGetValue(key, out tex) && tex != null) return tex;
            tex = Build(p);
            if (Cache.Count > 200) Cache.Clear();
            Cache[key] = tex;
            return tex;
        }

        static Bitmap Build(Person p)
        {
            uint s = (uint)p.PortraitSeed;
            System.Func<int, int> next = n => { s = s * 1664525u + 1013904223u; return (int)((s >> 8) % (uint)n); };

            C skin = Skins[next(Skins.Length)];
            int age = Math.Clamp(2026 - p.BirthYear, 30, 75);
            C hair = age > 60 && next(3) > 0 ? Hair[4] : age > 50 && next(2) == 0 ? Hair[3] : Hair[next(3)];
            bool bald = next(5) == 0;
            bool beard = next(4) == 0;

            C bg, cloth, accent;
            switch (p.Category)
            {
                case PersonCategory.Military:
                    bg = new C(0.12f, 0.17f, 0.13f); cloth = new C(0.28f, 0.34f, 0.22f); accent = new C(0.79f, 0.64f, 0.15f); break;
                case PersonCategory.Security:
                    bg = new C(0.10f, 0.12f, 0.20f); cloth = new C(0.15f, 0.18f, 0.30f); accent = new C(0.75f, 0.2f, 0.2f); break;
                default:
                    bg = new C(0.16f, 0.16f, 0.18f); cloth = new C(0.12f, 0.12f, 0.14f); accent = new C(0.85f, 0.85f, 0.88f); break;
            }
            if (p.Status == PersonStatus.Convicted || p.Status == PersonStatus.Detained) bg = new C(0.22f, 0.10f, 0.10f);

            var px = new C[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            // Çiyinlər / geyim
            for (int y = 0; y < 34; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - Size / 2f) / 44f, dy = (34 - y) / 34f;
                    if (dx * dx + dy * dy * 0.35f < 1.0f) px[y * Size + x] = cloth;
                }
            // Boyun
            Fill(px, 40, 56, 28, 40, skin * 0.9f);
            // Yaxa / qalstuk
            if (p.Category == PersonCategory.Civil)
            {
                for (int y = 8; y < 34; y++)
                {
                    int w = (34 - y) / 3;
                    Fill(px, 48 - w, 48 + w, y, y + 1, C.White * 0.95f);
                }
                Fill(px, 46, 50, 10, 32, new C(0.55f, 0.1f, 0.12f));
            }
            else
            {
                // Pagonlar və rütbə ulduzları
                Fill(px, 10, 30, 26, 31, accent);
                Fill(px, 66, 86, 26, 31, accent);
                int stars = Math.Clamp((int)p.Rank - 6, 0, 4);
                for (int k = 0; k < stars; k++)
                {
                    Fill(px, 13 + k * 4, 15 + k * 4, 27, 30, C.White);
                    Fill(px, 69 + k * 4, 71 + k * 4, 27, 30, C.White);
                }
            }
            // Baş
            Ellipse(px, 48, 60, 17, 21, skin);
            // Saç
            if (!bald) for (int y = 66; y < 83; y++)
                    for (int x = 28; x < 69; x++)
                    {
                        float dx = (x - 48) / 18f, dy = (y - 62) / 21f;
                        if (dx * dx + dy * dy < 1.0f && y > 70) px[y * Size + x] = hair;
                    }
            // Papaq (hərbi)
            if (p.Category == PersonCategory.Military && p.Rank >= Rank.MajorGeneral)
            {
                Fill(px, 28, 69, 74, 84, cloth * 0.85f);
                Fill(px, 26, 71, 72, 75, C.Black * 0.6f + cloth * 0.4f);
                Fill(px, 45, 52, 76, 82, accent);
            }
            // Gözlər
            Fill(px, 40, 44, 62, 64, new C(0.08f, 0.08f, 0.1f));
            Fill(px, 52, 56, 62, 64, new C(0.08f, 0.08f, 0.1f));
            // Ağız
            Fill(px, 43, 54, 49, 50, skin * 0.6f);
            if (beard) Ellipse(px, 48, 46, 13, 8, hair, 0.85f);

            // Çərçivə
            for (int i = 0; i < Size; i++)
            {
                px[i] = accent * 0.7f; px[(Size - 1) * Size + i] = accent * 0.7f;
                px[i * Size] = accent * 0.7f; px[i * Size + Size - 1] = accent * 0.7f;
            }

            var argb = new int[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    argb[(Size - 1 - y) * Size + x] = px[y * Size + x].Argb();
            var bmp = Bitmap.CreateBitmap(Size, Size, Bitmap.Config.Argb8888);
            bmp.SetPixels(argb, 0, Size, 0, 0, Size, Size);
            var tex = bmp;
            return tex;
        }

        static void Fill(C[] px, int x0, int x1, int y0, int y1, C c)
        {
            for (int y = Math.Max(0, y0); y < Math.Min(Size, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(Size, x1); x++)
                    px[y * Size + x] = new C(c.r, c.g, c.b);
        }

        static void Ellipse(C[] px, int cx, int cy, int rx, int ry, C c, float blend = 1f)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        var o = px[y * Size + x];
                        var n = C.Lerp(o, c, blend);
                        px[y * Size + x] = new C(n.r, n.g, n.b);
                    }
                }
        }
    }
}
