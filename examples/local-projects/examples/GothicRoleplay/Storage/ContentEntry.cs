using System.Security.Cryptography;
using System.Text;

namespace GothicRoleplay.Storage;

/// <summary>Address of one thing: file, section and id, e.g. crafting.json, recipes, stew.</summary>
public readonly record struct EntryKey(string Path, string Section, string Id)
{
    public override string ToString() => string.Join(" → ", new[] { Path, Section, Id }.Where(part => part.Length > 0));
}

/// <summary>How a thing lies in its section.</summary>
public enum EntryShape
{
    /// <summary>The whole section is one value.</summary>
    Value,
    /// <summary>A field of an object, whose name is the id.</summary>
    Map,
    /// <summary>An element of a list with the field "id" or "key".</summary>
    List,
    /// <summary>The whole file, e.g. an own character.</summary>
    File,
}

/// <summary>One row of the world content. Body is JSON in one line.</summary>
public sealed record ContentEntry(EntryKey Key, EntryShape Shape, int Position, string Body)
{
    public string Hash { get; } = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Body)))[..16];
}
