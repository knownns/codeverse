using System.Collections.Generic;
using UnityEngine;
using WorldDominion.Core.Model;

namespace WorldDominion.Runtime.UI
{
    /// <summary>
    /// Şəxsin prosedural portreti: dəri tonu, saç, geyim (hərbi forma, mülki kostyum,
    /// təhlükəsizlik forması) və rütbə nişanları toxumdan deterministik yaradılır.
    /// </summary>
    public static class PortraitFactory
    {
        const int Size = 96;
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        static readonly Color[] Skins =
        {
            new Color(0.96f, 0.82f, 0.70f), new Color(0.89f, 0.72f, 0.58f), new Color(0.78f, 0.60f, 0.45f),
            new Color(0.63f, 0.46f, 0.33f), new Color(0.47f, 0.33f, 0.23f), new Color(0.33f, 0.23f, 0.16f)
        };

        static readonly Color[] Hair =
        {
            new Color(0.10f, 0.08f, 0.07f), new Color(0.25f, 0.18f, 0.12f), new Color(0.45f, 0.33f, 0.20f),
            new Color(0.55f, 0.55f, 0.55f), new Color(0.80f, 0.80f, 0.80f), new Color(0.65f, 0.45f, 0.25f)
        };

        public static Texture2D Get(Person p)
        {
            string key = p.PortraitSeed + "_" + (int)p.Category + "_" + (int)p.Rank + "_" + (int)p.Status;
            Texture2D tex;
            if (Cache.TryGetValue(key, out tex) && tex != null) return tex;
            tex = Build(p);
            if (Cache.Count > 200) Cache.Clear();
            Cache[key] = tex;
            return tex;
        }

        static Texture2D Build(Person p)
        {
            uint s = (uint)p.PortraitSeed;
            System.Func<int, int> next = n => { s = s * 1664525u + 1013904223u; return (int)((s >> 8) % (uint)n); };

            Color skin = Skins[next(Skins.Length)];
            int age = Mathf.Clamp(2026 - p.BirthYear, 30, 75);
            Color hair = age > 60 && next(3) > 0 ? Hair[4] : age > 50 && next(2) == 0 ? Hair[3] : Hair[next(3)];
            bool bald = next(5) == 0;
            bool beard = next(4) == 0;

            Color bg, cloth, accent;
            switch (p.Category)
            {
                case PersonCategory.Military:
                    bg = new Color(0.12f, 0.17f, 0.13f); cloth = new Color(0.28f, 0.34f, 0.22f); accent = Theme.Gold; break;
                case PersonCategory.Security:
                    bg = new Color(0.10f, 0.12f, 0.20f); cloth = new Color(0.15f, 0.18f, 0.30f); accent = new Color(0.75f, 0.2f, 0.2f); break;
                default:
                    bg = new Color(0.16f, 0.16f, 0.18f); cloth = new Color(0.12f, 0.12f, 0.14f); accent = new Color(0.85f, 0.85f, 0.88f); break;
            }
            if (p.Status == PersonStatus.Convicted || p.Status == PersonStatus.Detained) bg = new Color(0.22f, 0.10f, 0.10f);

            var px = new Color[Size * Size];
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
                    Fill(px, 48 - w, 48 + w, y, y + 1, Color.white * 0.95f);
                }
                Fill(px, 46, 50, 10, 32, new Color(0.55f, 0.1f, 0.12f));
            }
            else
            {
                // Pagonlar və rütbə ulduzları
                Fill(px, 10, 30, 26, 31, accent);
                Fill(px, 66, 86, 26, 31, accent);
                int stars = Mathf.Clamp((int)p.Rank - 6, 0, 4);
                for (int k = 0; k < stars; k++)
                {
                    Fill(px, 13 + k * 4, 15 + k * 4, 27, 30, Color.white);
                    Fill(px, 69 + k * 4, 71 + k * 4, 27, 30, Color.white);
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
                Fill(px, 26, 71, 72, 75, Color.black * 0.6f + cloth * 0.4f);
                Fill(px, 45, 52, 76, 82, accent);
            }
            // Gözlər
            Fill(px, 40, 44, 62, 64, new Color(0.08f, 0.08f, 0.1f));
            Fill(px, 52, 56, 62, 64, new Color(0.08f, 0.08f, 0.1f));
            // Ağız
            Fill(px, 43, 54, 49, 50, skin * 0.6f);
            if (beard) Ellipse(px, 48, 46, 13, 8, hair, 0.85f);

            // Çərçivə
            for (int i = 0; i < Size; i++)
            {
                px[i] = accent * 0.7f; px[(Size - 1) * Size + i] = accent * 0.7f;
                px[i * Size] = accent * 0.7f; px[i * Size + Size - 1] = accent * 0.7f;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static void Fill(Color[] px, int x0, int x1, int y0, int y1, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(Size, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(Size, x1); x++)
                    px[y * Size + x] = new Color(c.r, c.g, c.b, 1);
        }

        static void Ellipse(Color[] px, int cx, int cy, int rx, int ry, Color c, float blend = 1f)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        var o = px[y * Size + x];
                        var n = Color.Lerp(o, c, blend);
                        px[y * Size + x] = new Color(n.r, n.g, n.b, 1);
                    }
                }
        }
    }
}
