using System;
using System.Collections.Generic;
using Cafe.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Step 6.10: draws the player's brand. This file makes the pictures (logo, names, menu board, cup wrap) out of the white masks and the
    /// letter atlas in Resources/UI/Brand (tools/PropMaker/brand_masks.js); BrandArt.World.cs puts them on things in the 3D world.
    /// Pictures are composed here on the processor and cached by what they show, so asking again costs nothing.
    /// A picture that no object in the world uses may be thrown away after many newer ones: ask again when you rebuild a window, do not keep it.
    /// </summary>
    public static partial class BrandArt
    {
        public const int LogoSize = 512, BoardWidth = 512, BoardHeight = 768;
        private const string Dir = "UI/Brand/";

        public static Color Rgb(int rgb) { return CharacterLook.Hex(rgb); }
        public static Color Main(BrandState b) { return Rgb(BrandCatalog.Main(b.Main).Rgb); }
        public static Color Second(BrandState b) { return Rgb(BrandCatalog.Second(b.Second).Rgb); }
        public static Color Cream { get { return Rgb(BrandCatalog.Cream); } }
        public static Color Ink { get { return Rgb(BrandCatalog.Ink); } }

        // ---- the cache -----------------------------------------------------------------------------------------------------------

        private enum Kind { Logo, Name, Board, Wrap }
        // how many pictures of each kind are kept besides the ones in use: the logo picker shows six shapes at once
        private static readonly int[] Keep = { 10, 6, 6, 2 };

        private struct Key : IEquatable<Key>
        {
            public Kind Kind;
            public string A, B, C, D, E, F;
            public int W, H, Ink, Paper;

            public bool Equals(Key o) { return Kind == o.Kind && W == o.W && H == o.H && Ink == o.Ink && Paper == o.Paper && A == o.A && B == o.B && C == o.C && D == o.D && E == o.E && F == o.F; }
            public override bool Equals(object o) { return o is Key && Equals((Key)o); }
            public override int GetHashCode()
            {
                unchecked
                {
                    int h = (int)Kind * 31 + W * 7 + H + Ink * 17 + Paper;
                    h = ((h * 31 + Hash(A)) * 31 + Hash(B)) * 31 + Hash(C);
                    return ((h * 31 + Hash(D)) * 31 + Hash(E)) * 31 + Hash(F);
                }
            }
            private static int Hash(string s) { return s == null ? 0 : s.GetHashCode(); }
        }

        private sealed class Item
        {
            public Texture2D Texture;
            public Color32[] Pixels;                 // logos only: the board and the wrap are drawn from them
            public UnityEngine.Object Material;      // made by the world part when first needed
            public readonly List<GameObject> Users = new List<GameObject>();
            public long Used;
        }

        private static readonly Dictionary<Key, Item> Items = new Dictionary<Key, Item>();
        private static long _clock;
        private static Key _pinned;

        /// <summary>Tell which brand is in use: its logo is never thrown away. Everything used by an object in the world is kept anyway.</summary>
        public static void InUse(BrandState b) { _pinned = b == null ? default(Key) : LogoKey(Kind.Logo, b); }

        private static Item Find(Key key)
        {
            Item item;
            if (!Items.TryGetValue(key, out item) || item.Texture == null) return null;
            item.Used = ++_clock;
            return item;
        }

        private static Item Add(Key key, Color32[] pixels, int w, int h, bool mipmaps)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, mipmaps);
            t.name = "Brand " + key.Kind;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels32(pixels);
            t.Apply(mipmaps, true);
            Item item = new Item { Texture = t, Used = ++_clock };
            Items[key] = item;
            Trim(key);
            return item;
        }

        private static void Trim(Key newest)
        {
            while (true)
            {
                int free = 0;
                Key oldest = default(Key);
                long age = long.MaxValue;
                foreach (KeyValuePair<Key, Item> kv in Items)
                {
                    if (kv.Key.Kind != newest.Kind || kv.Key.Equals(newest) || kv.Key.Equals(_pinned)) continue;
                    kv.Value.Users.RemoveAll(g => g == null);
                    if (kv.Value.Users.Count > 0) continue;
                    free++;
                    if (kv.Value.Used < age) { age = kv.Value.Used; oldest = kv.Key; }
                }
                if (free < Keep[(int)newest.Kind]) return;
                Item gone = Items[oldest];
                Items.Remove(oldest);
                if (gone.Material != null) UnityEngine.Object.Destroy(gone.Material);
                if (gone.Texture != null) UnityEngine.Object.Destroy(gone.Texture);
            }
        }

        private static Key LogoKey(Kind kind, BrandState b) { return new Key { Kind = kind, A = b.Shape, B = b.Picture, C = b.Letters, D = b.Main, E = b.Second }; }

        // ---- masks ---------------------------------------------------------------------------------------------------------------

        private sealed class Mask
        {
            public int W, H;
            public byte[] A;   // top row first; how much is covered
        }

        private static readonly Dictionary<string, Mask> Masks = new Dictionary<string, Mask>();
        private static readonly Dictionary<string, Texture2D> White = new Dictionary<string, Texture2D>();

        private static Mask Load(string name)
        {
            Mask m;
            if (Masks.TryGetValue(name, out m)) return m;
            TextAsset file = Resources.Load<TextAsset>(Dir + name);
            if (file == null) Debug.LogWarning("BrandArt: missing Resources/" + Dir + name);
            else
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (t.LoadImage(file.bytes))
                {
                    Color32[] px = t.GetPixels32();   // bottom row first
                    m = new Mask { W = t.width, H = t.height, A = new byte[t.width * t.height] };
                    for (int y = 0; y < m.H; y++)
                        for (int x = 0; x < m.W; x++) m.A[y * m.W + x] = px[(m.H - 1 - y) * m.W + x].r;
                }
                UnityEngine.Object.Destroy(t);
            }
            Masks[name] = m;
            return m;
        }

        private static Texture2D WhiteOnClear(string name)
        {
            Texture2D t;
            if (White.TryGetValue(name, out t) && t != null) return t;
            Mask m = Load(name);
            if (m == null) return null;
            Color32[] px = new Color32[m.W * m.H];
            for (int y = 0; y < m.H; y++)
                for (int x = 0; x < m.W; x++) px[(m.H - 1 - y) * m.W + x] = new Color32(255, 255, 255, m.A[y * m.W + x]);
            t = new Texture2D(m.W, m.H, TextureFormat.RGBA32, true);
            t.name = "Brand " + name;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply(true, true);
            White[name] = t;
            return t;
        }

        /// <summary>One of the 40 pictures, white on see-through (256): tint it in the window.</summary>
        public static Texture2D Picture(string id) { return WhiteOnClear("pic_" + id); }

        /// <summary>One of the 6 shapes, white on see-through (512).</summary>
        public static Texture2D ShapeMask(string id) { return WhiteOnClear("shape_" + id); }

        private static float Bilinear(byte[] a, int w, float x, float y, int x0, int y0, int x1, int y1)
        {
            // a sample inside the box x0..x1, y0..y1 (both ends included); x, y count from the middle of pixel 0
            x = Mathf.Clamp(x, x0, x1);
            y = Mathf.Clamp(y, y0, y1);
            int ix = (int)x, iy = (int)y, jx = ix < x1 ? ix + 1 : ix, jy = iy < y1 ? iy + 1 : iy;
            float fx = x - ix, fy = y - iy;
            float top = a[iy * w + ix] + (a[iy * w + jx] - a[iy * w + ix]) * fx, bottom = a[jy * w + ix] + (a[jy * w + jx] - a[jy * w + ix]) * fx;
            return top + (bottom - top) * fy;
        }

        // ---- letters -------------------------------------------------------------------------------------------------------------

        private struct Glyph
        {
            public int X, Y, W, H, Left, Top;
            public float Advance;
        }

        private static Dictionary<char, Glyph> _glyphs;
        private static Dictionary<int, float> _kern;
        private static Mask _atlas;
        private static float _em, _spread, _cap;

        private static bool Font()
        {
            if (_glyphs != null) return _atlas != null;
            _glyphs = new Dictionary<char, Glyph>();
            _kern = new Dictionary<int, float>();
            TextAsset table = Resources.Load<TextAsset>(Dir + "glyph_table");
            _atlas = Load("glyphs");
            if (table == null || _atlas == null) { Debug.LogWarning("BrandArt: the letter atlas is missing."); _atlas = null; return false; }
            JObject o = JObject.Parse(table.text);
            _em = (float)o["em"];
            _spread = (float)o["spread"];
            _cap = (float)o["cap"];
            foreach (KeyValuePair<string, JToken> kv in (JObject)o["glyphs"])
            {
                JArray g = (JArray)kv.Value;
                _glyphs[kv.Key[0]] = new Glyph { X = (int)g[0], Y = (int)g[1], W = (int)g[2], H = (int)g[3], Left = (int)g[4], Top = (int)g[5], Advance = (float)g[6] };
            }
            foreach (KeyValuePair<string, JToken> kv in (JObject)o["kern"]) _kern[kv.Key[0] << 16 | kv.Key[1]] = (float)kv.Value;
            return true;
        }

        private static float Kerning(string s, int i)
        {
            float k;
            return i > 0 && _kern.TryGetValue(s[i - 1] << 16 | s[i], out k) ? k : 0f;
        }

        /// <summary>How wide the text is when the letter size (em) is this many pixels.</summary>
        public static float TextWidth(string text, float em)
        {
            if (!Font()) return 0f;
            float w = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                Glyph g;
                if (_glyphs.TryGetValue(text[i], out g)) w += g.Advance + Kerning(text, i);
            }
            return w * em / _em;
        }

        /// <summary>Adds the text to a coverage picture (top row first). x is the left end of the text, y the base line.</summary>
        private static void Cover(byte[] cover, int width, int height, string text, float x, float baseline, float em)
        {
            if (!Font()) return;
            float scale = em / _em, pen = x;
            int n = scale < 0.6f ? 2 : 1;   // small letters: four samples a pixel
            for (int i = 0; i < text.Length; i++)
            {
                Glyph g;
                if (!_glyphs.TryGetValue(text[i], out g)) continue;
                pen += Kerning(text, i) * scale;
                if (g.W > 0)
                {
                    float left = pen + g.Left * scale, top = baseline + g.Top * scale;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(left)), x1 = Mathf.Min(width, Mathf.CeilToInt(left + g.W * scale));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(top)), y1 = Mathf.Min(height, Mathf.CeilToInt(top + g.H * scale));
                    for (int py = y0; py < y1; py++)
                        for (int px = x0; px < x1; px++)
                        {
                            float sum = 0f;
                            for (int sy = 0; sy < n; sy++)
                                for (int sx = 0; sx < n; sx++)
                                {
                                    float ax = (px + (sx + 0.5f) / n - left) / scale - 0.5f, ay = (py + (sy + 0.5f) / n - top) / scale - 0.5f;
                                    float v = Bilinear(_atlas.A, _atlas.W, g.X + ax, g.Y + ay, g.X, g.Y, g.X + g.W - 1, g.Y + g.H - 1);
                                    sum += Mathf.Clamp01((v / 255f - 0.5f) * 2f * _spread * scale * n + 0.5f);
                                }
                            byte c = (byte)(sum / (n * n) * 255f + 0.5f);
                            if (c > cover[py * width + px]) cover[py * width + px] = c;
                        }
                }
                pen += g.Advance * scale;
            }
        }

        private static Color32 Mix(Color32 a, Color32 b, int t)
        {
            return t <= 0 ? a : t >= 255 ? b : new Color32((byte)((a.r * (255 - t) + b.r * t + 127) / 255), (byte)((a.g * (255 - t) + b.g * t + 127) / 255),
                (byte)((a.b * (255 - t) + b.b * t + 127) / 255), a.a);
        }

        /// <summary>
        /// Writes one line of text into pixels laid out as SetPixels32 wants them (bottom row first). The box is in pixels from the TOP left.
        /// The letters are as large as the box allows (and at most maxEm, when given); a text that would get smaller than minEm is cut and ends
        /// in "..". align: -1 left, 0 middle, 1 right. Returns the letter size used.
        /// </summary>
        public static float DrawText(Color32[] pixels, int width, int height, string text, Rect box, Color ink, int align = 0, float maxEm = 0f, float minEm = 0f)
        {
            if (string.IsNullOrEmpty(text) || !Font()) return 0f;
            // capitals sit in the middle of the box; accents above them and tails below the line push the size down, never out of the box
            float above = _cap, below = 0f;
            foreach (char c in text)
            {
                Glyph g;
                if (!_glyphs.TryGetValue(c, out g) || g.W == 0) continue;
                above = Mathf.Max(above, -(g.Top + _spread));
                below = Mathf.Max(below, g.Top + g.H - _spread);
            }
            float em = box.height * _em / (above + below), wide = TextWidth(text, _em);
            if (maxEm > 0f) em = Mathf.Min(em, maxEm);
            if (wide > 0f) em = Mathf.Min(em, box.width * _em / wide);
            if (minEm > 0f && em < minEm)
            {
                em = Mathf.Min(minEm, box.height * _em / (above + below));
                int keep = text.Length - 1;
                while (keep > 1 && TextWidth(text.Substring(0, keep).TrimEnd() + "..", em) > box.width) keep--;
                text = text.Substring(0, keep).TrimEnd() + "..";
            }
            float w = TextWidth(text, em);
            float x = align < 0 ? box.x : align > 0 ? box.x + box.width - w : box.x + (box.width - w) * 0.5f;
            float baseline = box.y + box.height * 0.5f + (above - below) * 0.5f * em / _em;
            byte[] cover = new byte[width * height];
            Cover(cover, width, height, text, x, baseline, em);
            Color32 colour = ink;
            for (int py = 0; py < height; py++)
                for (int px = 0; px < width; px++)
                {
                    int c = cover[py * width + px];
                    if (c == 0) continue;
                    int i = (height - 1 - py) * width + px;
                    pixels[i] = Mix(pixels[i], colour, c);
                }
            return em;
        }

        // ---- the logo ------------------------------------------------------------------------------------------------------------

        /// <summary>The logo, 512 x 512, see-through outside the shape: shape in the main colour, ring in the second, content in cream.</summary>
        public static Texture2D Logo(BrandState b) { return LogoItem(b).Texture; }

        private static Item LogoItem(BrandState b)
        {
            Key key = LogoKey(Kind.Logo, b);
            Item item = Find(key);
            if (item != null) return item;
            Color32[] px = ComposeLogo(b);
            item = Add(key, px, LogoSize, LogoSize, true);
            item.Pixels = px;
            return item;
        }

        /// <summary>The same layout as tools/PropMaker/logo.js, whose drawing space is 200 x 200.</summary>
        private static Color32[] ComposeLogo(BrandState b)
        {
            const int S = LogoSize;
            const float U = S / 200f;
            Mask shape = Load("shape_" + b.Shape), ring = Load("ring_" + b.Shape);
            Mask picture = string.IsNullOrEmpty(b.Picture) ? null : Load("pic_" + b.Picture);
            string letters = b.Letters ?? "";
            float k = b.Shape == "plate" ? 0.72f : b.Shape == "shield" ? 0.86f : 1f;
            byte[] content = new byte[S * S];
            if (picture != null)
            {
                float side = (letters.Length > 0 ? 0.40f : 0.52f) * k * 200f * U;
                float cy = (letters.Length > 0 ? 76f : b.Shape == "shield" ? 92f : 100f) * U;
                float left = S * 0.5f - side * 0.5f, top = cy - side * 0.5f, step = picture.W / side;
                for (int y = Mathf.Max(0, (int)top); y < Mathf.Min(S, Mathf.CeilToInt(top + side)); y++)
                    for (int x = Mathf.Max(0, (int)left); x < Mathf.Min(S, Mathf.CeilToInt(left + side)); x++)
                        content[y * S + x] = (byte)(Bilinear(picture.A, picture.W, (x + 0.5f - left) * step - 0.5f, (y + 0.5f - top) * step - 0.5f, 0, 0, picture.W - 1, picture.H - 1) + 0.5f);
            }
            if (letters.Length > 0 && Font())
            {
                bool both = picture != null;
                float em = (both ? 40f : new[] { 0f, 110f, 84f, 62f }[Mathf.Min(3, letters.Length)] * (k < 0.8f ? 0.85f : 1f)) * U;
                // two places where logo.js lets letters cross the ring: wide ones such as "WWW" are shrunk, and under a picture they sit
                // a little higher on the plate and the shield, which get narrow at the bottom
                float wide = TextWidth(letters, em), most = (both && k < 1f ? 100f : 148f * k) * U;
                if (wide > most) { em *= most / wide; wide = most; }
                float baseline = (both ? b.Shape == "plate" ? 147f : b.Shape == "shield" ? 150f : 158f : b.Shape == "shield" ? 116f : 122f) * U;
                Cover(content, S, S, letters, (S - wide) * 0.5f, baseline, em);
            }
            Color32 main = Main(b), second = Second(b), cream = Cream;
            Color32[] px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x;
                    Color32 c = main;   // also outside the shape, so the edge never picks up a dark fringe
                    if (ring != null) c = Mix(c, second, ring.A[i]);
                    c = Mix(c, cream, content[i]);
                    c.a = shape != null ? shape.A[i] : (byte)255;
                    px[(S - 1 - y) * S + x] = c;
                }
            return px;
        }

        /// <summary>Lays a logo over pixels (bottom row first), size x size with its top left corner at (left, top) from the top.</summary>
        private static void Stamp(Color32[] pixels, int width, int height, Color32[] logo, float left, float top, float size)
        {
            const int S = LogoSize;
            float step = S / size;
            for (int y = Mathf.Max(0, (int)top); y < Mathf.Min(height, Mathf.CeilToInt(top + size)); y++)
                for (int x = Mathf.Max(0, (int)left); x < Mathf.Min(width, Mathf.CeilToInt(left + size)); x++)
                {
                    int r = 0, g = 0, bl = 0, a = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            int u = (int)((x + (sx + 0.5f) / 3f - left) * step), v = (int)((y + (sy + 0.5f) / 3f - top) * step);
                            if (u < 0 || v < 0 || u >= S || v >= S) continue;
                            Color32 c = logo[(S - 1 - v) * S + u];
                            r += c.r * c.a; g += c.g * c.a; bl += c.b * c.a; a += c.a;
                        }
                    if (a == 0) continue;
                    int i = (height - 1 - y) * width + x;
                    pixels[i] = Mix(pixels[i], new Color32((byte)(r / a), (byte)(g / a), (byte)(bl / a), 255), a / 9);
                }
        }

        private static Color32[] Filled(int count, Color32 c)
        {
            Color32[] px = new Color32[count];
            for (int i = 0; i < count; i++) px[i] = c;
            return px;
        }

        private static int Pack(Color c)
        {
            Color32 k = c;
            return k.r << 24 | k.g << 16 | k.b << 8 | k.a;
        }

        // ---- names ---------------------------------------------------------------------------------------------------------------

        /// <summary>The name in the middle of a plate, as large as fits.</summary>
        public static Texture2D NameTexture(BrandState b, int width, int height, Color ink, Color paper) { return NameItem(b, width, height, ink, paper).Texture; }

        private static Item NameItem(BrandState b, int width, int height, Color ink, Color paper)
        {
            Key key = new Key { Kind = Kind.Name, A = b.Name, W = width, H = height, Ink = Pack(ink), Paper = Pack(paper) };
            Item item = Find(key);
            if (item != null) return item;
            Color32[] px = Filled(width * height, paper);
            float mx = height * 0.16f, my = height * 0.13f;
            DrawText(px, width, height, b.Name, new Rect(mx, my, width - 2f * mx, height - 2f * my), ink);
            return Add(key, px, width, height, true);
        }

        // ---- the menu board ------------------------------------------------------------------------------------------------------

        /// <summary>Step 11.2: a dish name that starts with this gets a small gold star on the board (the signature dish).</summary>
        public const string StarMark = "\u0001";

        /// <summary>A small five-pointed gold star, its middle at (cx, cy) from the top left.</summary>
        private static void GoldStar(Color32[] px, int w, int h, float cx, float cy, float radius)
        {
            Color32 gold = Rgb(0xF4B731);
            for (int y = (int)(cy - radius); y <= (int)(cy + radius); y++)
                for (int x = (int)(cx - radius); x <= (int)(cx + radius); x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float dx = x - cx, dy = y - cy;
                    // how far this direction is from the nearest point (0) towards the notch between two points (36 degrees)
                    double a = (System.Math.Atan2(dx, -dy) * 180.0 / System.Math.PI + 360.0) % 72.0;
                    a = System.Math.Min(a, 72.0 - a) * System.Math.PI / 180.0;
                    double notch = radius * 0.45, step = 36.0 * System.Math.PI / 180.0;
                    double edge = radius * notch * System.Math.Sin(step) / (radius * System.Math.Sin(a) + notch * System.Math.Sin(step - a));
                    if (dx * dx + dy * dy <= edge * edge) px[(h - 1 - y) * w + x] = gold;
                }
        }


        private static BrandState _boardBrand;
        private static readonly string[] BoardRows = new string[9];
        private static Item _boardLast;
        private static Key _boardKey;

        /// <summary>The face of the menu board: logo, "Menu", and up to four dishes with their prices (the price texts as they should show).</summary>
        public static Texture2D BoardTexture(BrandState b, IList<string> names, IList<string> prices) { return BoardItem(b, names, prices).Texture; }

        private static Item BoardItem(BrandState b, IList<string> names, IList<string> prices)
        {
            int rows = Mathf.Min(4, names == null ? 0 : names.Count);
            // nothing changed: the same picture, without building a key
            bool same = _boardLast != null && _boardBrand != null && b.Shape == _boardBrand.Shape && b.Picture == _boardBrand.Picture && b.Letters == _boardBrand.Letters
                && b.Main == _boardBrand.Main && b.Second == _boardBrand.Second && b.Board == _boardBrand.Board;
            for (int i = 0; same && i < 4; i++)
                same = BoardRows[i * 2] == (i < rows ? names[i] : null) && BoardRows[i * 2 + 1] == (i < rows && prices != null && i < prices.Count ? prices[i] : null);
            if (same && Find(_boardKey) == _boardLast) return _boardLast;
            for (int i = 0; i < 4; i++)
            {
                BoardRows[i * 2] = i < rows ? names[i] : null;
                BoardRows[i * 2 + 1] = i < rows && prices != null && i < prices.Count ? prices[i] : null;
            }
            Key key = LogoKey(Kind.Board, b);
            key.F = b.Board + "\n" + string.Join("\n", BoardRows, 0, 8);
            _boardBrand = b.Copy();
            _boardKey = key;
            _boardLast = Find(key);
            if (_boardLast != null) return _boardLast;

            const int W = BoardWidth, H = BoardHeight;
            Color back, text, title;
            if (b.Board == BrandCatalog.Paper) { back = Rgb(0xFFF8E8); text = Ink; title = Main(b); }
            else if (b.Board == BrandCatalog.Wood) { back = Rgb(0xA8703F); text = Cream; title = Cream; }
            else if (b.Board == BrandCatalog.Lightbox) { back = Color.white; text = Main(b); title = Main(b); }
            else { back = Rgb(0x2E3A3A); text = Cream; title = Second(b); }
            Color32[] px = Filled(W * H, back);
            Stamp(px, W, H, LogoItem(b).Pixels, (W - 250) * 0.5f, 30f, 250f);
            DrawText(px, W, H, "Menu", new Rect(40f, 312f, W - 80, 66f), title);
            for (int i = 0; i < rows; i++)
            {
                float top = 420f + i * 80f, right = W - 34f, priceWidth = 0f;
                string price = BoardRows[i * 2 + 1];
                if (!string.IsNullOrEmpty(price))
                {
                    float em = DrawText(px, W, H, price, new Rect(right - 160f, top, 160f, 48f), text, 1, 52f);
                    priceWidth = TextWidth(price, em) + 20f;
                }
                string name = BoardRows[i * 2];
                float left = 34f;
                if (name.StartsWith(StarMark))
                {
                    name = name.Substring(StarMark.Length);
                    GoldStar(px, W, H, left + 16f, top + 24f, 17f);
                    left += 40f;
                }
                DrawText(px, W, H, name, new Rect(left, top, right - left - priceWidth, 48f), text, -1, 52f, 40f);
            }
            return _boardLast = Add(key, px, W, H, true);
        }

        // ---- cups, bags, boxes ---------------------------------------------------------------------------------------------------

        /// <summary>For something wrapped in the brand (a cup, a bag, a box): cream with a band in the main colour and the logo above it.</summary>
        public static Texture2D WrapTexture(BrandState b)
        {
            Key key = LogoKey(Kind.Wrap, b);
            Item item = Find(key);
            if (item != null) return item.Texture;
            const int S = 512;
            Color32[] px = Filled(S * S, Cream);
            Color32 main = Main(b);
            for (int y = 356; y < 456; y++)
                for (int x = 0; x < S; x++) px[(S - 1 - y) * S + x] = main;
            Stamp(px, S, S, LogoItem(b).Pixels, 106f, 36f, 300f);
            return Add(key, px, S, S, true).Texture;
        }
    }
}
