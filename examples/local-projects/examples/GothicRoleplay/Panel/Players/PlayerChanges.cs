using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Players;

namespace GothicRoleplay.Panel.Players;

/// <summary>
/// Changes of a character asked for on the page. They work the same whether the player is on the server or not; showing
/// them in the game is up to the caller. Every method returns what was done, for the journal.
/// </summary>
internal sealed partial class PlayerChanges(BehaviorContent content, Func<string, NpcIdentity?> identityOf, Func<string, string> titleOf)
{
    public const int MostItems = 1000;
    /// <summary>Raises of attributes, points and the like: more is a typing mistake.</summary>
    private const int MostPoints = 1_000_000;

    public string Apply(EditedPlayer edited, PanelRequest request)
    {
        PlayerCharacter character = edited.Character;
        return request.Text("act") switch
        {
            "item" => SetItem(edited, request.DemandText("item"), request.Number("value")),
            "guild" => ChangeGuild(edited, request.DemandText("guild")),
            "reputation" => SetReputation(character, request.DemandText("community"), request.Number("value")),
            "vendetta" => SetVendetta(character, request.DemandText("community"), request.Flag("isOn")),
            "affinity" => SetAffinity(character, request.DemandText("npc"), request.Number("value")),
            "forgetNpc" => ForgetNpc(character, request.DemandText("npc")),
            "forgive" => Forgive(character),
            "startMission" => StartMission(character, request.DemandText("mission")),
            "finishMission" => FinishMission(character, request.DemandText("mission")),
            "forgetMission" => ForgetMission(character, request.DemandText("mission")),
            "learn" => Learn(character, request.DemandText("recipe")),
            "unlearn" => Unlearn(character, request.DemandText("recipe")),
            "attribute" => SetAttribute(character, request.DemandText("attribute"), request.Number("value")),
            "description" => Describe(character, request.Text("text")),
            "fact" => SetFact(character, request.DemandText("fact"), request.Number("value")),
            "forgetFact" => ForgetFact(character, request.DemandText("fact")),
            "forgetPerson" => ForgetPerson(character, request.DemandText("person")),
            _ => ChangeLife(character, request),
        };
    }

    private string SetItem(EditedPlayer edited, string name, int wanted)
    {
        if (!edited.HasItems)
        {
            throw new PanelException(Tr("This character has no inventory yet, because it has not entered the game."));
        }

        string item = name.Trim().ToUpperInvariant();
        if (edited.Items.AmountOf(item) == 0 && !content.Goods.ContainsKey(item) && content.Items.Find(item) is null)
        {
            throw new PanelException(Tr($"There is no item {item}."));
        }

        int amount = Math.Clamp(wanted, 0, Math.Max(MostItems, edited.Items.AmountOf(item)));
        int change = amount - edited.Items.AmountOf(item);
        if (change > 0)
        {
            edited.Items.Add(item, change);
        }
        else if (change < 0)
        {
            edited.Items.TryTake(item, -change);
        }

        return $"{titleOf(item)} x {amount}";
    }

    private string ChangeGuild(EditedPlayer edited, string guild)
    {
        if (!content.Settings.Guilds.TryGetValue(guild, out GuildDef? found))
        {
            throw new PanelException(Tr($"There is no guild '{guild}'."));
        }

        edited.Join(guild);
        return Tr($"guild {found.Label}");
    }

    private string SetReputation(PlayerCharacter character, string community, int value)
    {
        string label = LabelOf(community);
        character.Relations.SetReputation(community, value);
        return Tr($"reputation {label} = {character.Relations.ReputationIn(community)}");
    }

    private string SetVendetta(PlayerCharacter character, string community, bool isOn)
    {
        string label = LabelOf(community);
        if (isOn)
        {
            character.Relations.SwearVendetta(community);
            return Tr($"revenge: {label}");
        }

        character.Relations.EndVendetta(community);
        return Tr($"end of the revenge: {label}");
    }

    private string LabelOf(string community) => content.Settings.Communities.TryGetValue(community, out CommunityDef? place)
        ? place.Label
        : throw new PanelException(Tr($"There is no community '{community}'."));

    private string SetAffinity(PlayerCharacter character, string npc, int value)
    {
        // Somebody already met may be gone from the world.
        NpcIdentity identity = identityOf(npc)
            ?? character.Relations.Npcs.Where(bond => bond.Key == npc).Select(bond => new NpcIdentity(bond.Key, bond.Name, bond.Label, bond.Community, "")).FirstOrDefault()
            ?? throw new PanelException(Tr("There is no such character."));
        character.Relations.SetAffinity(identity, value);
        return Tr($"affinity {identity.Name} = {character.Relations.AffinityOf(npc)}");
    }

    private static string ForgetNpc(PlayerCharacter character, string npc) =>
        character.Relations.ForgetNpc(npc) ? Tr($"never met: {npc}") : throw new PanelException(Tr("There is no such character."));

    private static string Forgive(PlayerCharacter character)
    {
        character.Relations.Forgive();
        return Tr("grudges and revenge forgotten");
    }

    private static string Describe(PlayerCharacter character, string text)
    {
        character.Description = PlainText.CleanLines(text, PlayerCharacter.DescriptionLength, PlayerCharacter.DescriptionLines);
        return Tr("description changed");
    }

    private static string ForgetPerson(PlayerCharacter character, string person) =>
        character.ForgetPerson(person) ? Tr("a known person forgotten") : throw new PanelException(Tr("There is no such character."));

    private string Learn(PlayerCharacter character, string recipe)
    {
        if (!content.Items.Recipes.TryGetValue(recipe, out RecipeDefinition? definition))
        {
            throw new PanelException(Tr($"There is no recipe '{recipe}'."));
        }

        character.Learn(recipe);
        return Tr($"recipe learned: {definition.Name}");
    }

    private static string Unlearn(PlayerCharacter character, string recipe) =>
        character.Unlearn(recipe) ? Tr($"recipe forgotten: {recipe}") : throw new PanelException(Tr("The player does not know this recipe."));

    private static string SetAttribute(PlayerCharacter character, string name, int value)
    {
        if (!Enum.TryParse(name, out PlayerAttribute attribute) || !Enum.IsDefined(attribute))
        {
            throw new PanelException(Tr($"There is no attribute '{name}'."));
        }

        int raised = Math.Clamp(value, -MostItems, MostItems);
        character.Raise(attribute, raised - character.Raised.GetValueOrDefault(attribute));
        return $"{PlayerAttributes.NameOf(attribute)} {ItemText.Signed(raised)}";
    }

    private static string SetFact(PlayerCharacter character, string fact, int value)
    {
        character.Memory.Remember(fact.Trim(), value, DateTimeOffset.UtcNow);
        return $"{fact} = {value}";
    }

    private static string ForgetFact(PlayerCharacter character, string fact) =>
        character.Memory.Forget(fact) ? Tr($"forgotten: {fact}") : throw new PanelException(Tr("The world does not remember that."));
}
