using System.Buffers.Binary;
using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>
/// The road net and freepoints of a .ZEN world (a BIN_SAFE archive). Reads only these objects and skips the rest. The
/// format: an entry is a byte of the type and data, and an object is opened by the text "[name class version number]".
/// </summary>
internal sealed partial class ZenWorld
{
    private const byte Text = 0x01, Integer = 0x02, Real = 0x03, Byte = 0x04, Word = 0x05, Bool = 0x06, Vector = 0x07;
    private const byte Color = 0x08, Raw = 0x09, RawFloat = 0x10, Enum = 0x11, Hash = 0x12;
    private const int SpotPositionOffset = 24;
    private const int SpotRotationOffset = 36;

    private readonly byte[] data;
    private int at;

    private ZenWorld(byte[] data) => this.data = data;

    public Dictionary<string, WorldPoint> Waypoints { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string From, string To)> Roads { get; } = [];
    public List<WorldPoint> Freepoints { get; } = [];

    public List<WorldStation> Stations { get; } = [];

    public static ZenWorld Read(byte[] data)
    {
        var world = new ZenWorld(data);
        world.ReadFreepoints();
        world.ReadStations();
        world.ReadChests();
        world.ReadWayNet();
        return world;
    }

    private (byte Type, ReadOnlyMemory<byte> Value) Next()
    {
        while (data[at] == Hash)
        {
            at += 5;
        }

        byte type = data[at++];
        int size = type switch
        {
            Text or Raw or RawFloat => ReadLength(),
            Integer or Real or Bool or Color or Enum => 4,
            Byte => 1,
            Word => 2,
            Vector => 12,
            _ => throw new InvalidDataException($"Unknown entry {type} in the world, byte {at - 1}."),
        };

        ReadOnlyMemory<byte> value = data.AsMemory(at, size);
        at += size;
        return (type, value);
    }

    private int ReadLength()
    {
        int length = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at));
        at += 2;
        return length;
    }

    private int Find(byte[] wanted, int from)
    {
        int found = data.AsSpan(from).IndexOf(wanted);
        return found < 0 ? -1 : from + found;
    }

    private static float AngleOf(float x, float z) => (MathF.Atan2(x, z) * 180 / MathF.PI + 360) % 360;

    private static float AsReal(ReadOnlyMemory<byte> value) => BinaryPrimitives.ReadSingleLittleEndian(value.Span);

    private static string AsText(ReadOnlyMemory<byte> value) => Encoding.Latin1.GetString(value.Span);

    private static float[] AsVector(ReadOnlyMemory<byte> value) =>
    [
        BinaryPrimitives.ReadSingleLittleEndian(value.Span),
        BinaryPrimitives.ReadSingleLittleEndian(value.Span[4..]),
        BinaryPrimitives.ReadSingleLittleEndian(value.Span[8..]),
    ];
}
