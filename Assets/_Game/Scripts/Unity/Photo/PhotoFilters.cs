using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// The photo filters (step 1.4). The ids match <c>ScrapbookState.Filters</c> in Core. <see cref="Apply"/> changes the pixels of the
    /// saved picture; the live preview in photo mode is only a tint (see PhotoBar).
    /// </summary>
    public static class PhotoFilters
    {
        public static readonly string[] Ids = { "none", "warm", "film", "bw", "polaroid" };
        public static readonly string[] Names = { "None", "Warm", "Film", "Black & white", "Polaroid frame" };

        public static string NameOf(string id)
        {
            for (int i = 0; i < Ids.Length; i++) if (Ids[i] == id) return Names[i];
            return Names[0];
        }

        /// <summary>Returns the filtered picture (the same texture for colour filters, a bigger new one for the frame). Day is written on the polaroid frame.</summary>
        public static Texture2D Apply(Texture2D src, string filter, int day)
        {
            switch (filter)
            {
                case "warm": PerPixel(src, Warm); return src;
                case "film": PerPixel(src, Film); return src;
                case "bw": PerPixel(src, Mono); return src;
                case "polaroid": return Polaroid(src, day);
                default: return src;
            }
        }

        private delegate Color32 PixelFn(Color32 c, int x, int y);

        private static void PerPixel(Texture2D t, PixelFn fn)
        {
            Color32[] px = t.GetPixels32();
            int w = t.width;
            for (int i = 0; i < px.Length; i++) px[i] = fn(px[i], i % w, i / w);
            t.SetPixels32(px);
            t.Apply(false);
        }

        private static byte B(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255); }

        private static Color32 Warm(Color32 c, int x, int y)
        {
            return new Color32(B(c.r * 1.07f + 8f), B(c.g * 1.0f + 3f), B(c.b * 0.86f), 255);
        }

        private static Color32 Mono(Color32 c, int x, int y)
        {
            float l = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            return new Color32(B(l), B(l), B(l), 255);
        }

        /// <summary>Slight fade (lifted blacks, softer whites), a little less colour, and a fixed film grain.</summary>
        private static Color32 Film(Color32 c, int x, int y)
        {
            float l = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            float r = Mathf.Lerp(l, c.r, 0.82f), g = Mathf.Lerp(l, c.g, 0.82f), b = Mathf.Lerp(l, c.b, 0.82f);
            r = r * 0.86f + 26f; g = g * 0.86f + 24f; b = b * 0.86f + 22f;
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            float grain = ((h & 255) / 255f - 0.5f) * 22f;
            return new Color32(B(r + grain), B(g + grain), B(b + grain), 255);
        }

        // ---------- polaroid ----------

        private static Texture2D Polaroid(Texture2D src, int day)
        {
            int w = src.width, h = src.height;
            int side = Mathf.Max(8, w / 28);
            int bottom = side * 3;
            int nw = w + side * 2, nh = h + side + bottom;
            Texture2D dst = new Texture2D(nw, nh, TextureFormat.RGB24, false);
            Color32 paper = new Color32(250, 247, 240, 255);
            Color32[] px = new Color32[nw * nh];
            for (int i = 0; i < px.Length; i++) px[i] = paper;
            Color32[] s = src.GetPixels32();
            for (int y = 0; y < h; y++)
                System.Array.Copy(s, y * w, px, (y + bottom) * nw + side, w);   // the photo sits above the thick bottom edge
            DrawText(px, nw, nh, "DAY " + day, nw / 2, bottom / 2, Mathf.Max(2, bottom / 14), new Color32(70, 58, 50, 255));
            dst.SetPixels32(px);
            dst.Apply(false);
            return dst;
        }

        // a tiny 3x5 pixel font: only what the frame needs ("DAY" and digits)
        private static string Glyph(char ch)
        {
            switch (ch)
            {
                case 'D': return "110101101101110";
                case 'A': return "010101111101101";
                case 'Y': return "101101010010010";
                case '0': return "111101101101111";
                case '1': return "010110010010111";
                case '2': return "111001111100111";
                case '3': return "111001111001111";
                case '4': return "101101111001001";
                case '5': return "111100111001111";
                case '6': return "111100111101111";
                case '7': return "111001001001001";
                case '8': return "111101111101111";
                case '9': return "111101111001111";
                default: return null;
            }
        }

        private static void DrawText(Color32[] px, int w, int h, string text, int cx, int cy, int scale, Color32 col)
        {
            int cell = 4 * scale;                      // 3 wide + 1 gap
            int total = text.Length * cell - scale;
            int x0 = cx - total / 2, y0 = cy - (5 * scale) / 2;
            for (int k = 0; k < text.Length; k++)
            {
                string g = Glyph(text[k]);
                if (g == null) continue;
                for (int gy = 0; gy < 5; gy++)
                    for (int gx = 0; gx < 3; gx++)
                    {
                        if (g[gy * 3 + gx] != '1') continue;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                            {
                                int x = x0 + k * cell + gx * scale + sx;
                                int y = y0 + (4 - gy) * scale + sy;   // texture rows go bottom-up
                                if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = col;
                            }
                    }
            }
        }
    }

    /// <summary>Where photo files live, and loading them back (small copies for the scrapbook so many photos do not eat memory).</summary>
    public static class PhotoStore
    {
        public static string Folder { get { return System.IO.Path.Combine(Application.persistentDataPath, "Photos"); } }

        /// <summary>The path inside the game's own folder. Only the file name part is used, so a hand-edited save cannot point elsewhere.</summary>
        public static string PathOf(string file) { return System.IO.Path.Combine(Folder, System.IO.Path.GetFileName(file ?? "")); }

        private static readonly System.Collections.Generic.Dictionary<string, Texture2D> Thumbs = new System.Collections.Generic.Dictionary<string, Texture2D>();
        private static string _bigFile;
        private static Texture2D _big;

        /// <summary>A small picture (about 360 px wide) or null if the file is missing.</summary>
        public static Texture2D Thumb(string file)
        {
            Texture2D t;
            if (Thumbs.TryGetValue(file, out t) && t != null) return t;
            t = Load(file, 360);
            if (Thumbs.Count > 120) ClearThumbs();
            if (t != null) Thumbs[file] = t;
            return t;
        }

        /// <summary>A larger picture (about 1100 px wide) for the big view; only one is kept.</summary>
        public static Texture2D Big(string file)
        {
            if (_bigFile == file && _big != null) return _big;
            if (_big != null) Object.Destroy(_big);
            _big = Load(file, 1100);
            _bigFile = _big != null ? file : null;
            return _big;
        }

        public static void ClearThumbs()
        {
            foreach (System.Collections.Generic.KeyValuePair<string, Texture2D> kv in Thumbs) if (kv.Value != null) Object.Destroy(kv.Value);
            Thumbs.Clear();
        }

        public static void Forget(string file)
        {
            Texture2D t;
            if (Thumbs.TryGetValue(file, out t)) { if (t != null) Object.Destroy(t); Thumbs.Remove(file); }
            if (_bigFile == file) { if (_big != null) Object.Destroy(_big); _big = null; _bigFile = null; }
        }

        private static Texture2D Load(string file, int maxWidth)
        {
            try
            {
                string path = PathOf(file);
                if (!System.IO.File.Exists(path)) return null;
                Texture2D full = new Texture2D(2, 2, TextureFormat.RGB24, false);
                if (!full.LoadImage(System.IO.File.ReadAllBytes(path))) { Object.Destroy(full); return null; }
                if (full.width <= maxWidth) return full;
                int w = maxWidth, h = Mathf.Max(1, Mathf.RoundToInt(full.height * (maxWidth / (float)full.width)));
                RenderTexture rt = RenderTexture.GetTemporary(w, h, 0);
                Graphics.Blit(full, rt);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D small = new Texture2D(w, h, TextureFormat.RGB24, false);
                small.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                small.Apply(false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(full);
                return small;
            }
            catch (System.Exception) { return null; }
        }

        /// <summary>Delete the file in the game's own folder (never the copy in Pictures).</summary>
        public static void Delete(string file)
        {
            Forget(file);
            try { string p = PathOf(file); if (System.IO.File.Exists(p)) System.IO.File.Delete(p); } catch (System.Exception) { }
        }
    }
}
