using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Server → client: objects placed with the F4 editor. IsWhole: forget all the earlier ones first. Gone: ids of removed ones.
/// Kinds: numbers of BuiltKind. Places: x, y, z of each one; Angles: yaw, pitch, roll of each one, in degrees.
/// </summary>
[Message(77)]
public sealed record BuiltMessage(
    bool IsWhole,
    string[] Gone,
    string[] Ids,
    int[] Kinds,
    string[] Models,
    string[] Names,
    float[] Places,
    float[] Angles,
    float[] Scales,
    bool[] Solid);
