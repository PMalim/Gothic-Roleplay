using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Client → server: the journal was opened, send the present state of missions.</summary>
[Message(35)]
public sealed record MissionsRequestMessage(bool Open);

/// <summary>
/// The journal: missions in progress first, then finished ones. Goals: rows "instance|name|has|needs"; empty: nothing to
/// gather.
/// </summary>
[Message(36)]
public sealed record MissionsMessage(
    string[] Ids,
    string[] Titles,
    string[] Givers,
    string[] Texts,
    string[] Goals,
    string[] Rewards,
    bool[] Done);

/// <summary>The player picked up something a mission needs. Receiver: whom to bring the whole set to.</summary>
[Message(37)]
public sealed record MissionProgressMessage(string Title, string Item, int Have, int Need, string Receiver);

[Message(38)]
public sealed record MissionAbandonMessage(string Mission);
