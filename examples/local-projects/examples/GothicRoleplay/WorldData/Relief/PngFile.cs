using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace GothicRoleplay.WorldData.Relief;

/// <summary>Writes an RGB picture as PNG without additional libraries.</summary>
internal static class PngFile
{
    public static void Write(string path, int width, int height, byte[] pixels)
    {
        using FileStream file = File.Create(path);
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        // 8 bits per channel, RGB.
        header[8] = 8;
        header[9] = 2;
        WriteChunk(file, "IHDR", header);
        WriteChunk(file, "IDAT", Compress(width, height, pixels));
        WriteChunk(file, "IEND", []);
    }

    private static byte[] Compress(int width, int height, byte[] pixels)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.SmallestSize))
        {
            int stride = width * 3;
            var line = new byte[stride + 1];
            // Filter 1: every byte is the difference to the pixel on its left.
            line[0] = 1;
            for (int row = 0; row < height; row++)
            {
                ReadOnlySpan<byte> source = pixels.AsSpan(row * stride, stride);
                for (int i = 0; i < stride; i++)
                {
                    line[i + 1] = (byte)(source[i] - (i >= 3 ? source[i - 3] : 0));
                }

                zlib.Write(line);
            }
        }

        return output.ToArray();
    }

    private static void WriteChunk(Stream file, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        file.Write(length);
        byte[] body = [.. Encoding.ASCII.GetBytes(type), .. data];
        file.Write(body);

        var checksum = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(checksum, Checksum(body));
        file.Write(checksum);
    }

    private static uint Checksum(byte[] data)
    {
        uint value = uint.MaxValue;
        foreach (byte part in data)
        {
            value ^= part;
            for (int bit = 0; bit < 8; bit++)
            {
                value = (value & 1) != 0 ? (value >> 1) ^ 0xEDB88320 : value >> 1;
            }
        }

        return ~value;
    }
}
