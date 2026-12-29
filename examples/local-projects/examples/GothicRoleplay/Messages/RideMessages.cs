using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Client -> server: the wanted gait. Never an entity id, speed or position: the server owns the pairing.</summary>
[Message(49)]
public sealed record RideInputMessage(byte Motion);

/// <summary>Server -> client: who rides which horse and how.</summary>
[Message(50)]
public sealed record RideStateMessage(int Rider, int Horse, byte Motion, int Serial, byte Side);

/// <summary>Client -> server: a strike or a shot. The target is only a proposal: the server checks the weapon, timing, position and arc.</summary>
[Message(51)]
public sealed record SaddleInputMessage(byte Action, int Target, int Sequence);

/// <summary>Server -> client: an arrow shot from the saddle.</summary>
[Message(52)]
public sealed record SaddleArrowMessage(int Rider, float X, float Y, float Z, float EndX, float EndY, float EndZ, int Millis);
