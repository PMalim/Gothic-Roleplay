using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>A VDF archive of Gothic: the list of files and reading one of them.</summary>
internal sealed class VdfArchive : IDisposable
{
    private const int HeaderOffset = 256;
    private const int EntrySize = 80;
    private const uint DirectoryFlag = 0x80000000;

    private readonly FileStream stream;
    private readonly Dictionary<string, (long Offset, int Size)> files = new(StringComparer.OrdinalIgnoreCase);

    public VdfArchive(string path)
    {
        stream = File.OpenRead(path);
        try
        {
            ReadDirectory();
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public bool Contains(string name) => files.ContainsKey(name);

    public byte[] Read(string name)
    {
        (long offset, int size) = files[name];
        return ReadAt(offset, size);
    }

    public void Dispose() => stream.Dispose();

    private void ReadDirectory()
    {
        byte[] header = ReadAt(HeaderOffset, 40);
        int count = BitConverter.ToInt32(header, 16);
        if (count < 0 || (long)count * EntrySize > stream.Length)
        {
            throw new InvalidDataException("This is not a VDF archive.");
        }

        byte[] table = ReadAt(BitConverter.ToUInt32(header, 32), count * EntrySize);
        for (int entry = 0; entry < table.Length; entry += EntrySize)
        {
            if ((BitConverter.ToUInt32(table, entry + 72) & DirectoryFlag) != 0)
            {
                continue;
            }

            string name = Encoding.Latin1.GetString(table, entry, 64).Trim();
            files[name] = (BitConverter.ToUInt32(table, entry + 64), BitConverter.ToInt32(table, entry + 68));
        }
    }

    private byte[] ReadAt(long offset, int size)
    {
        var data = new byte[size];
        stream.Position = offset;
        stream.ReadExactly(data);
        return data;
    }
}
