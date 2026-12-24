// Textures made in code (BrandArt): just enough of Texture2D, with a small PNG reader and writer.
using System;
using System.IO;
using System.IO.Compression;

namespace UnityEngine
{
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }

    public class Texture2D : Texture
    {
        public string path;   // the image file the page points at
        public TextureWrapMode wrapMode;
        public FilterMode filterMode;
        public int anisoLevel;
        private Color32[] _pixels;   // bottom row first, as in Unity
        private string _data;

        public Texture2D() { }
        public Texture2D(int width, int height) { this.width = width; this.height = height; _pixels = new Color32[width * height]; }
        public Texture2D(int width, int height, TextureFormat format, bool mipmaps) : this(width, height) { }

        public static Texture2D whiteTexture { get { return new Texture2D(); } }

        /// <summary>What the page shows: the file, or the pixels as a data address.</summary>
        public string Source
        {
            get
            {
                if (path != null) return new Uri(path).AbsoluteUri;
                if (_pixels == null) return null;
                return _data ?? (_data = "data:image/png;base64," + Convert.ToBase64String(Png()));
            }
        }

        public Color32[] GetPixels32() { return (Color32[])_pixels.Clone(); }
        public void SetPixels32(Color32[] px) { _pixels = (Color32[])px.Clone(); _data = null; }
        public void Apply(bool mipmaps = true, bool makeNoLongerReadable = false) { }

        /// <summary>8 bit PNG files without interlacing: grey, grey and alpha, RGB or RGBA.</summary>
        public bool LoadImage(byte[] file)
        {
            Func<int, int> big = i => file[i] << 24 | file[i + 1] << 16 | file[i + 2] << 8 | file[i + 3];
            if (file.Length < 33 || file[0] != 0x89 || file[24] != 8 || file[28] != 0) return false;
            int w = big(16), h = big(20), type = file[25];
            int bpp = type == 0 ? 1 : type == 4 ? 2 : type == 2 ? 3 : type == 6 ? 4 : 0;
            if (bpp == 0) return false;
            var packed = new MemoryStream();
            for (int at = 8; at + 8 <= file.Length; at += 12 + big(at))
                if (file[at + 4] == 'I' && file[at + 5] == 'D' && file[at + 6] == 'A' && file[at + 7] == 'T') packed.Write(file, at + 8, big(at));
            packed.Position = 0;
            var raw = new MemoryStream();
            using (var z = new ZLibStream(packed, CompressionMode.Decompress)) z.CopyTo(raw);
            byte[] data = raw.ToArray();
            int row = w * bpp;
            var line = new byte[row];
            var above = new byte[row];
            width = w; height = h; _pixels = new Color32[w * h]; _data = null;
            for (int y = 0; y < h; y++)
            {
                int filter = data[y * (row + 1)];
                Array.Copy(data, y * (row + 1) + 1, line, 0, row);
                for (int i = 0; i < row; i++)
                {
                    int a = i >= bpp ? line[i - bpp] : 0, b = above[i], c = i >= bpp ? above[i - bpp] : 0;
                    int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    int add = filter == 1 ? a : filter == 2 ? b : filter == 3 ? (a + b) / 2 : filter == 4 ? (pa <= pb && pa <= pc ? a : pb <= pc ? b : c) : 0;
                    line[i] = (byte)(line[i] + add);
                }
                for (int x = 0; x < w; x++)
                {
                    int i = x * bpp;
                    byte g = line[i];
                    _pixels[(h - 1 - y) * w + x] = bpp >= 3 ? new Color32(g, line[i + 1], line[i + 2], bpp == 4 ? line[i + 3] : (byte)255)
                        : new Color32(g, g, g, bpp == 2 ? line[i + 1] : (byte)255);
                }
                Array.Copy(line, above, row);
            }
            return true;
        }

        private byte[] Png()
        {
            var raw = new byte[height * (width * 4 + 1)];
            int at = 0;
            for (int y = height - 1; y >= 0; y--)
            {
                raw[at++] = 0;
                for (int x = 0; x < width; x++)
                {
                    Color32 c = _pixels[y * width + x];
                    raw[at++] = c.r; raw[at++] = c.g; raw[at++] = c.b; raw[at++] = c.a;
                }
            }
            var packed = new MemoryStream();
            using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) z.Write(raw, 0, raw.Length);
            var png = new MemoryStream();
            png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
            var head = new byte[13];
            Big(head, 0, width); Big(head, 4, height); head[8] = 8; head[9] = 6;
            Chunk(png, "IHDR", head);
            Chunk(png, "IDAT", packed.ToArray());
            Chunk(png, "IEND", new byte[0]);
            return png.ToArray();
        }

        private static void Big(byte[] b, int at, int v) { b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v; }

        private static void Chunk(Stream s, string name, byte[] data)
        {
            var all = new byte[data.Length + 12];
            Big(all, 0, data.Length);
            for (int i = 0; i < 4; i++) all[4 + i] = (byte)name[i];
            data.CopyTo(all, 8);
            uint crc = 0xFFFFFFFF;
            for (int i = 4; i < data.Length + 8; i++)
            {
                crc ^= all[i];
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
            }
            Big(all, data.Length + 8, (int)~crc);
            s.Write(all, 0, all.Length);
        }
    }
}
