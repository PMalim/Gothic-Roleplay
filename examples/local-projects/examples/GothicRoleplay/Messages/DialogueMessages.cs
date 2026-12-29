using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// A step of a talk with an NPC: the player's question (empty at the start), the answer and lines to choose from. Locked:
/// they are seen but requirements are missing.
/// </summary>
[Message(18)]
public sealed record DialogueMessage(int Npc, string Name, string Question, string Answer, string[] Options, bool[] Locked);

/// <summary>Client → server: number of the chosen topic; <see cref="EndOption"/> ends the conversation.</summary>
[Message(19)]
public sealed record DialogueChoiceMessage(byte Option)
{
    public const byte EndOption = 255;
}

/// <summary>The server closes the conversation and trade (the player walked away, a fight, death).</summary>
[Message(20)]
public sealed record DialogueEndMessage(int Npc);

/// <summary>
/// State of the trade, sent on opening and after every transaction. Name: the market, Goods: its goods, Wanted: what it buys
/// from the player and for how much.
/// </summary>
[Message(21)]
public sealed record TradeMessage(
    int Npc,
    string Name,
    int Gold,
    string[] Goods,
    string[] GoodsTitles,
    int[] GoodsAmounts,
    int[] GoodsPrices,
    string[] Wanted,
    int[] WantedAmounts,
    int[] WantedPrices);

/// <summary>Client → server: buying (Buys) or selling.</summary>
[Message(22)]
public sealed record TradeRequestMessage(bool Buys, string Item, int Amount);
