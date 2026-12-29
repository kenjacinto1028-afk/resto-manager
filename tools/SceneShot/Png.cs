// Just enough PNG reading and writing for pictures the game makes in code (8 bit, not interlaced). Rows here are top row first.
using System; using System.IO; using System.IO.Compression; using System.Linq;
public static class Png
{
    private static int Int(byte[] b, int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];

    /// <summary>Returns RGBA bytes, 4 per pixel, or null.</summary>
    public static byte[] Read(byte[] file, out int width, out int height)
    {
        width = height = 0; if (file == null || file.Length < 40 || file[1] != 'P') return null;
        var data = new MemoryStream(); int type = 0;
        for (int i = 8; i + 8 <= file.Length;)
        {
            int n = Int(file, i); string name = System.Text.Encoding.ASCII.GetString(file, i + 4, 4);
            if (name == "IHDR") { width = Int(file, i + 8); height = Int(file, i + 12); if (file[i + 16] != 8 || file[i + 20] != 0) return null; type = file[i + 17]; }
            if (name == "IDAT") data.Write(file, i + 8, n);
            i += n + 12;
        }
        int bpp = type == 0 ? 1 : type == 2 ? 3 : type == 4 ? 2 : type == 6 ? 4 : 0; if (bpp == 0) return null;
        data.Position = 0; var raw = new MemoryStream(); using (var z = new ZLibStream(data, CompressionMode.Decompress)) z.CopyTo(raw);
        byte[] r = raw.ToArray(), prev = new byte[width * bpp], row = new byte[width * bpp], outp = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int f = r[y * (row.Length + 1)];
            for (int x = 0; x < row.Length; x++)
            {
                int a = x >= bpp ? row[x - bpp] : 0, b = prev[x], c = x >= bpp ? prev[x - bpp] : 0, p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                int pred = f == 1 ? a : f == 2 ? b : f == 3 ? (a + b) / 2 : f == 4 ? (pa <= pb && pa <= pc ? a : pb <= pc ? b : c) : 0;
                row[x] = (byte)(r[y * (row.Length + 1) + 1 + x] + pred);
            }
            for (int x = 0; x < width; x++)
            {
                int o = (y * width + x) * 4, i = x * bpp;
                outp[o] = row[i]; outp[o + 1] = row[i + (bpp > 2 ? 1 : 0)]; outp[o + 2] = row[i + (bpp > 2 ? 2 : 0)]; outp[o + 3] = bpp == 4 ? row[i + 3] : bpp == 2 ? row[i + 1] : (byte)255;
            }
            Array.Copy(row, prev, row.Length);
        }
        return outp;
    }

    public static byte[] Write(byte[] rgba, int width, int height)
    {
        var raw = new MemoryStream(); for (int y = 0; y < height; y++) { raw.WriteByte(0); raw.Write(rgba, y * width * 4, width * 4); }
        var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) z.Write(raw.ToArray());
        var file = new MemoryStream(); file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Put(int v) => file.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v });
        void Chunk(string name, byte[] body)
        {
            byte[] all = System.Text.Encoding.ASCII.GetBytes(name).Concat(body).ToArray(); uint crc = 0xFFFFFFFF;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1; }
            Put(body.Length); file.Write(all); Put((int)~crc);
        }
        Chunk("IHDR", new byte[] { (byte)(width >> 24), (byte)(width >> 16), (byte)(width >> 8), (byte)width, (byte)(height >> 24), (byte)(height >> 16), (byte)(height >> 8), (byte)height, 8, 6, 0, 0, 0 });
        Chunk("IDAT", packed.ToArray()); Chunk("IEND", new byte[0]);
        return file.ToArray();
    }
}
