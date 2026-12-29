using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Client → server: the player asks somebody nearby to trade.</summary>
[Message(78)]
public sealed record ExchangeAskMessage(int Player);

/// <summary>Somebody asks the player to trade. Seconds: how long the question waits; 0: it is no longer valid.</summary>
[Message(79)]
public sealed record ExchangeInviteMessage(int Player, int Seconds);

/// <summary>Client → server: the answer to the invitation.</summary>
[Message(80)]
public sealed record ExchangeReplyMessage(bool IsAccepted);

/// <summary>
/// Both offers. Version changes with every change of an offer. Left: how many the player still has besides the offer.
/// Player: the other side; -1: the trade is over.
/// </summary>
[Message(81)]
public sealed record ExchangeMessage(
    int Player,
    int Version,
    bool HaveAgreed,
    bool HasPartnerAgreed,
    string[] Given,
    int[] GivenAmounts,
    string[] Received,
    string[] ReceivedTitles,
    int[] ReceivedAmounts,
    string[] Left,
    int[] LeftAmounts);

/// <summary>Client → server: so many pieces of the item are in the offer now; 0 takes it back.</summary>
[Message(82)]
public sealed record ExchangeOfferMessage(string Item, int Amount);

/// <summary>Client → server: the player agrees to the offers of that version, or takes the consent back.</summary>
[Message(83)]
public sealed record ExchangeAgreeMessage(int Version, bool HasAgreed);

/// <summary>Client → server: the player ends the trade.</summary>
[Message(84)]
public sealed record ExchangeLeaveMessage();
