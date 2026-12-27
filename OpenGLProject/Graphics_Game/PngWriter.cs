using System.IO.Compression;
using System.Text;

namespace Refraction.OpenGL;

/// <summary>最小 PNG 编码器（8-bit RGB），用于截图验证。</summary>
internal static class PngWriter
{
    public static void Write(string path, int width, int height, byte[] rgb)
    {
        var stride = width * 3;
        var raw = new byte[height * (stride + 1)];
        for (var y = 0; y < height; y++)
        {
            var src = (height - 1 - y) * stride; // OpenGL 原点在左下，PNG 原点在左上
            var dst = y * (stride + 1);
            raw[dst] = 0; // filter: none
            Buffer.BlockCopy(rgb, src, raw, dst + 1, stride);
        }

        using var stream = File.Create(path);
        stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var ihdr = new byte[13];
        WriteInt32BE(ihdr, 0, width);
        WriteInt32BE(ihdr, 4, height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 2;  // color type: truecolor
        WriteChunk(stream, "IHDR", ihdr);

        byte[] compressed;
        using (var ms = new MemoryStream())
        {
            using (var z = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true))
                z.Write(raw);
            compressed = ms.ToArray();
        }
        WriteChunk(stream, "IDAT", compressed);
        WriteChunk(stream, "IEND", Array.Empty<byte>());
    }

    private static void WriteChunk(Stream stream, string type, byte[] data)
    {
        var length = new byte[4];
        WriteInt32BE(length, 0, data.Length);
        stream.Write(length);

        var body = new byte[4 + data.Length];
        var typeBytes = Encoding.ASCII.GetBytes(type);
        Buffer.BlockCopy(typeBytes, 0, body, 0, 4);
        Buffer.BlockCopy(data, 0, body, 4, data.Length);
        stream.Write(body);

        var crc = new byte[4];
        WriteInt32BE(crc, 0, (int)Crc32(body));
        stream.Write(crc);
    }

    private static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFFu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return crc ^ 0xFFFFFFFFu;
    }

    private static void WriteInt32BE(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }
}
