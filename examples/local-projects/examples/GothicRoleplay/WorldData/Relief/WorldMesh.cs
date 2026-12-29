using System.Buffers.Binary;
using System.Text;

namespace GothicRoleplay.WorldData.Relief;

/// <summary>A triangle of the world mesh (cm) with the colour of its material.</summary>
internal readonly record struct MeshTriangle(Position A, Position B, Position C, uint Color, bool IsWater);

/// <summary>The mesh of terrain and buildings from a .ZEN world: the blocks "MeshAndBsp".</summary>
internal static class WorldMesh
{
    private const ushort MaterialChunk = 0xB020, VertexChunk = 0xB030, PolygonChunk = 0xB050, EndChunk = 0xB060;
    private const int ChunkHeader = 6;
    /// <summary>The plane, flags and sector number between the material and the list of vertices.</summary>
    private const int PolygonHeader = 24;
    private const byte PortalFlags = 0b0000_0011, GhostFlag = 0b0100_0000;
    private const byte WaterGroup = 5;

    private sealed record Material(uint Color, bool IsWater);

    public static IEnumerable<MeshTriangle> Read(byte[] world)
    {
        int at = world.AsSpan().IndexOf("[MeshAndBsp"u8);
        // Text, a zero byte, then the version and the size of the block.
        at += world.AsSpan(at).IndexOf((byte)']') + 1 + 8;
        Material[] materials = [];
        Position[] vertices = [];
        while (true)
        {
            ushort chunk = BinaryPrimitives.ReadUInt16LittleEndian(world.AsSpan(at));
            int length = BinaryPrimitives.ReadInt32LittleEndian(world.AsSpan(at + 2));
            ReadOnlyMemory<byte> data = world.AsMemory(at + ChunkHeader, length);
            at += ChunkHeader + length;
            switch (chunk)
            {
                case MaterialChunk:
                    materials = ReadMaterials(data.Span);
                    break;
                case VertexChunk:
                    vertices = ReadVertices(data.Span);
                    break;
                case PolygonChunk:
                    return Triangles(data, materials, vertices);
                case EndChunk:
                    throw new InvalidDataException("The mesh of the world has no polygons.");
            }
        }
    }

    private static Material[] ReadMaterials(ReadOnlySpan<byte> data)
    {
        var materials = new List<Material>();
        ReadOnlySpan<byte> marker = "zCMaterial\0"u8;
        while (data.IndexOf(marker) is >= 0 and int found)
        {
            data = data[(found + marker.Length)..];
            data = data[(data.IndexOf((byte)0) + 1)..];
            materials.Add(new Material(BinaryPrimitives.ReadUInt32LittleEndian(data[1..]), data[0] == WaterGroup));
        }

        return [.. materials];
    }

    private static Position[] ReadVertices(ReadOnlySpan<byte> data)
    {
        var vertices = new Position[BinaryPrimitives.ReadInt32LittleEndian(data)];
        for (int i = 0; i < vertices.Length; i++)
        {
            ReadOnlySpan<byte> spot = data[(4 + i * 12)..];
            vertices[i] = new Position(
                BinaryPrimitives.ReadSingleLittleEndian(spot),
                BinaryPrimitives.ReadSingleLittleEndian(spot[4..]),
                BinaryPrimitives.ReadSingleLittleEndian(spot[8..]));
        }

        return vertices;
    }

    private static IEnumerable<MeshTriangle> Triangles(ReadOnlyMemory<byte> data, Material[] materials, Position[] vertices)
    {
        int count = BinaryPrimitives.ReadInt32LittleEndian(data.Span);
        int at = 4;
        for (int polygon = 0; polygon < count; polygon++)
        {
            Material material = materials[BinaryPrimitives.ReadInt16LittleEndian(data.Span[at..])];
            byte flags = data.Span[at + 20];
            int corners = data.Span[at + PolygonHeader - 1];
            int first = at + PolygonHeader;
            at = first + corners * 8;
            if ((flags & (PortalFlags | GhostFlag)) != 0)
            {
                continue;
            }

            Position Corner(int index) => vertices[BinaryPrimitives.ReadInt32LittleEndian(data.Span[(first + index * 8)..])];
            for (int corner = 2; corner < corners; corner++)
            {
                yield return new MeshTriangle(Corner(0), Corner(corner - 1), Corner(corner), material.Color, material.IsWater);
            }
        }
    }
}
