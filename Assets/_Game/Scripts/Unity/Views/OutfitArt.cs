using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 12.3: the prints on the shirts, drawn in code: one small repeating picture per print and pair of colours, shared by
    /// everybody who wears it. tools/CharacterMaker (cloth_uv) lays it upright on the body and in rings around the arms.
    /// </summary>
    public static class OutfitArt
    {
        public static readonly string[] Patterns = { "stripes", "pinstripes", "dots", "gingham", "plaid", "flowers", "hearts", "zigzag" };

        private const int Size = 64;
        private static readonly Dictionary<string, Texture2D> Made = new Dictionary<string, Texture2D>();
        private static readonly Color Yolk = new Color(1f, 0.82f, 0.37f);

        /// <summary>The picture for a print, or null for a plain shirt.</summary>
        public static Texture2D Print(string pattern, Color cloth, Color trim)
        {
            if (string.IsNullOrEmpty(pattern)) return null;
            string key = pattern + ColorUtility.ToHtmlStringRGB(cloth) + ColorUtility.ToHtmlStringRGB(trim);
            Texture2D t;
            if (Made.TryGetValue(key, out t) && t != null) return t;
            Color32[] px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color c = Color.black;
                    for (int s = 0; s < 4; s++) c += At(pattern, (x + 0.25f + 0.5f * (s & 1)) / Size, (y + 0.25f + 0.5f * (s >> 1)) / Size, cloth, trim) * 0.25f;   // soft edges
                    c.a = 1f;
                    px[y * Size + x] = c;
                }
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            t.name = "Print " + key;
            t.wrapMode = TextureWrapMode.Repeat;
            t.anisoLevel = 2;
            t.SetPixels32(px);
            t.Apply(true, true);
            Made[key] = t;
            return t;
        }

        private static Color At(string pattern, float u, float v, Color cloth, Color trim)
        {
            switch (pattern)
            {
                case "stripes": return Mathf.Repeat(v * 2f, 1f) < 0.5f ? trim : cloth;
                case "pinstripes": return Mathf.Repeat(v * 3f, 1f) < 0.28f ? trim : cloth;
                case "zigzag": return Mathf.Repeat(v * 2f + Mathf.PingPong(u * 4f, 1f) * 0.6f, 1f) < 0.4f ? trim : cloth;
                case "gingham": return Color.Lerp(cloth, trim, (Mathf.Repeat(u * 2f, 1f) < 0.5f ? 0.45f : 0f) + (Mathf.Repeat(v * 2f, 1f) < 0.5f ? 0.45f : 0f));
                case "plaid":
                {
                    float a = Mathf.Repeat(u * 1f, 1f), b = Mathf.Repeat(v * 1f, 1f);
                    float wide = (a < 0.4f ? 0.4f : 0f) + (b < 0.4f ? 0.4f : 0f);
                    bool thin = (a > 0.66f && a < 0.74f) || (b > 0.66f && b < 0.74f);
                    return thin ? Color.Lerp(cloth, Color.white, 0.75f) : Color.Lerp(cloth, trim, wide);
                }
            }
            // two of something in each picture, one higher than the other
            float x = Mathf.Repeat(u, 1f), y = Mathf.Repeat(v, 1f);
            if (x >= 0.5f) { x -= 0.5f; y = Mathf.Repeat(y + 0.5f, 1f); }
            x = (x - 0.25f) / 0.25f; y = (y - 0.5f) / 0.25f;   // -1..1 across, the motif in the middle
            float r = Mathf.Sqrt(x * x + y * y);
            if (pattern == "dots") return r < 0.62f ? trim : cloth;
            if (pattern == "flowers")
            {
                if (r < 0.28f) return Yolk;
                return r < 0.62f + 0.24f * Mathf.Cos(5f * Mathf.Atan2(x, y)) ? trim : cloth;
            }
            // hearts
            float hx = x * 1.35f, hy = y * 1.35f + 0.1f, q = hx * hx + hy * hy - 1f;
            return q * q * q - hx * hx * hy * hy * hy < 0f ? trim : cloth;
        }
    }
}
