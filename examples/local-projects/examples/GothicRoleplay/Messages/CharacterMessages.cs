using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Client → server: the window of the own character was opened.</summary>
[Message(56)]
public sealed record CharacterRequestMessage(bool Open);

/// <summary>What the client cannot know about its own character. The recipe arrays have the same length.</summary>
[Message(57)]
public sealed record CharacterMessage(
    string Description,
    string Guild,
    string Home,
    string Calling,
    string[] Perks,
    int PlayMinutes,
    int UnknownRecipes,
    string[] RecipeNames,
    string[] RecipeItems,
    int[] RecipeAmounts,
    string[] RecipeStations,
    string[] RecipeNeeds);

/// <summary>Client → server: the new description of the own character. Lines are separated by '\n'.</summary>
[Message(58)]
public sealed record DescriptionSaveMessage(string Text);

/// <summary>Client → server: what does this player look like?</summary>
[Message(59)]
public sealed record DescriptionRequestMessage(int Player);

/// <summary>The description of a player nearby, or of the receiver after saving it.</summary>
[Message(60)]
public sealed record DescriptionMessage(int Player, string Text);
