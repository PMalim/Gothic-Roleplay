using System.Text.Json;
using System.Text.Json.Nodes;
using GothicRoleplay.Areas;
using GothicRoleplay.Characters;
using GothicRoleplay.Characters.Day;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor.Mobs;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Npcs;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Panel.Content;
using GothicRoleplay.Prologue;
using GothicRoleplay.Rules;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;

namespace GothicRoleplay;

/// <summary>Panel: dictionaries for forms, which is everything one can choose from.</summary>
public sealed partial class Gamemode
{
    /// <summary>Types the forms show beyond the file of a character.</summary>
    private static readonly Type[] EditedTypes =
    [
        typeof(MissionDefinition), typeof(ItemField), typeof(DialogueDefinition),
        typeof(RecipeDefinition), typeof(StationDefinition), typeof(ItemDefinition), typeof(ItemAnimation), typeof(BonusDefinition), typeof(MarketDefinition), typeof(MarketItem),
        typeof(Settings), typeof(Place), typeof(GroupRule), typeof(BehaviorBlock), typeof(CharacterBehavior), typeof(Routine),
        typeof(PrologueScene), typeof(HomeDefinition), typeof(CallingDefinition), typeof(OriginPerks), typeof(StartItem), typeof(PointDef),
        typeof(LifeRules), typeof(JobSite), typeof(Spot), typeof(RentRoom), typeof(BeastPrey), typeof(BeastPack), typeof(Raid), typeof(Gate), typeof(Patrol), typeof(Wanted), typeof(Pocket), typeof(House), typeof(TownEvent), typeof(Area), typeof(BeastVisit),
    ];

    private static readonly Lazy<JsonObject> PanelSchema = new(() => NpcSchema.Build(EditedTypes));

    /// <summary>E.g. "Lobart: I am looking for work."</summary>
    private string DialogueTitle(BehaviorContent content, string id, DialogueDefinition dialogue)
    {
        string who = string.Join(", ", content.Dialogues.OwnersOf(id).Select(owner => content.NameOfGroup(owner) ?? (NameOf(owner) is { Length: > 0 } name ? name : owner)));
        string what = dialogue.Kind switch
        {
            DialogueKind.Greeting => Tr("greets: "),
            DialogueKind.Farewell => Tr("says goodbye: "),
            _ => "",
        };
        return Tr($"{(who.Length > 0 ? who : Tr("Everybody"))}: {what}{(dialogue.Player.Length > 0 ? dialogue.Player : dialogue.Text.First)}");
    }

    /// <summary>A section of the file as it was written, so the page can show the default values of a block.</summary>
    private static JsonNode? ContentOf(BehaviorContent content, string file, string section) =>
        content.Source.Find(file) is { } text ? JsonNode.Parse(text, documentOptions: Json.DocumentOptions)?[section]?.DeepClone() : null;

    /// <summary>What has grown on the field, who tends it by their routine and whether somebody works there now.</summary>
    private object DescribeField(string id, ItemField field) => new
    {
        grown = fields.GetValueOrDefault(id)?.Growth.Grown ?? 0,
        soil = field.Work is null ? (double?)null : Math.Round(SoilOf(id).Value),
        growth = field.Work is { } work ? Math.Round(SoilOf(id).GrowthIn(work) * 100) : 100,
        workers = director.Agents
            .Where(agent => FieldCheck.WorkersOf(field, [agent.Spec.Resident]).Any())
            .Select(agent => new { agent.Key, agent.Name, isDead = !agent.IsAlive }).ToArray(),
        working = WorkersAt(field).Select(agent => agent.Name).ToArray(),
    };

    /// <summary>
    /// Only shelves that now hold another number of pieces than the list, and in how many minutes that evens out.
    /// </summary>
    private Dictionary<string, object> DescribeMarket(string id, MarketDefinition market)
    {
        MarketStock stock = StockOf(id);
        TimeSpan now = server.Clock.Elapsed;
        return market.Items.Keys
            .Select(item => (Item: item, Left: stock.RestockIn(item, market, now)))
            .Where(shelf => shelf.Left is not null)
            .ToDictionary(shelf => shelf.Item, shelf => (object)new { amount = stock.AmountOf(shelf.Item, market, now), minutes = (int)Math.Ceiling(shelf.Left!.Value.TotalMinutes) });
    }

    private object DescribeCatalog()
    {
        BehaviorContent content = director.Content;
        Settings settings = content.Settings;
        static object Kinds<T>(IEnumerable<RuleKind<T>> kinds) =>
            kinds.Select(kind => new { kind.Name, shape = kind.Shape.ToString(), kind.Help, kind.Example }).ToArray();

        return new
        {
            schema = PanelSchema.Value.DeepClone(),
            requirements = Kinds(Requirement.Kinds),
            actions = Kinds(StoryActions.Kinds),
            objects = DayThings.Objects.ToDictionary(thing => thing.Key, thing => thing.Value.Name),
            objectItems = DayThings.Objects.Where(thing => thing.Value.Items.Length > 0).ToDictionary(thing => thing.Key, thing => thing.Value.Items),
            objectPlaces = content.Stations.All.Where(station => DayThings.Objects.ContainsKey(station.Scheme)),
            poses = DayThings.Poses,
            moves = DayThings.Animations,
            factions = settings.Factions.Keys.Select(id => new { id, color = ColorOf(id), community = director.CommunityOf(id) }).ToArray(),
            communities = settings.Communities.ToDictionary(place => place.Key, place => place.Value.Label),
            guilds = settings.Guilds.ToDictionary(guild => guild.Key, guild => guild.Value.Label),
            facts = FactFinder.In(content.Source).Union(content.Prologue.Facts, StringComparer.OrdinalIgnoreCase).ToDictionary(fact => fact, _ => ""),
            dialogues = content.Dialogues.Dialogues.ToDictionary(dialogue => dialogue.Key, dialogue => DialogueTitle(content, dialogue.Key, dialogue.Value)),
            professions = content.Blocks.Professions.ToDictionary(profession => profession.Key, profession => profession.Value.Name),
            professionDetails = ContentOf(content, BlockBook.FileName, "professions"),
            professionUsers = content.Khorinis.Residents.Where(resident => resident.Profession.Length > 0).GroupBy(resident => resident.Profession, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(users => users.Key, users => users.Count()),
            blocks = content.Blocks.Blocks.ToDictionary(block => block.Key, block => block.Value.Name),
            blockUsers = content.Khorinis.Residents.SelectMany(resident => resident.Behaviors.Select(behavior => behavior.Block).OfType<string>().Distinct())
                .GroupBy(block => block).ToDictionary(users => users.Key, users => users.Count()),
            waiting = content.Khorinis.Residents.Where(resident => !resident.IsPlaced)
                .Select(resident => new { resident.Key, resident.Name, resident.Label, isOwn = resident.IsCustom, isWaiting = true, color = ColorOf(resident.Faction) }).ToArray(),
            blockDetails = ContentOf(content, BlockBook.FileName, "blocks"),
            routines = content.Routines.Routines.ToDictionary(routine => routine.Key, routine => routine.Value.Name),
            routineDetails = ContentOf(content, RoutineBook.FileName, "routines"),
            treeParameters = content.Trees.Names.ToDictionary(name => name, name => CharacterTree.ParametersIn(content.Trees, name)),
            places = content.Places.All.ToDictionary(place => place.Id, _ => ""),
            missions = content.Missions.Missions.ToDictionary(mission => mission.Key, mission => mission.Value.Title),
            fields = content.Missions.Fields.ToDictionary(field => field.Key, field => $"{field.Value.Item} ({TitleOf(field.Value.Item)})"),
            fieldStates = content.Missions.Fields.ToDictionary(field => field.Key, field => DescribeField(field.Key, field.Value)),
            areas = content.Areas.Areas.ToDictionary(area => area.Key, area => area.Value.Name),
            visits = content.Areas.Visits.ToDictionary(visit => visit.Id, visit => Tr($"{visit.Visit.Name} ({visit.Area.Name})")),
            mobs = MobCatalog.Build(content),
            markets = content.Markets.Markets.ToDictionary(market => market.Key, market => market.Value.Name),
            marketStates = content.Markets.Markets.ToDictionary(market => market.Key, market => DescribeMarket(market.Key, market.Value)),
            items = content.Catalog.Items.Order(StringComparer.Ordinal).ToDictionary(item => item, TitleOf),
            rooms = content.Life.Rooms.ToDictionary(room => room.Key, room => room.Value.Name),
            houses = content.Life.Houses.ToDictionary(house => house.Key, house => house.Value.Name),
            packs = content.Life.Packs.ToDictionary(pack => pack.Key, _ => ""),
            gods = content.Life.Gods.ToDictionary(god => god.Key, god => god.Value.Name),
            patrols = content.Life.Patrols.ToDictionary(patrol => patrol.Key, patrol => patrol.Value.Title),
            horses = content.Khorinis.Residents.Where(Panel.Players.PlayerChanges.IsHorse).ToDictionary(horse => horse.Key, horse => horse.Name),
            recipes = content.Items.Recipes.ToDictionary(recipe => recipe.Key, recipe => recipe.Value.Name),
            stations = content.Items.Stations.ToDictionary(station => station.Key, station => new { station.Value.Name, station.Value.Schemes }),
            bonuses = content.Items.Bonuses.ToDictionary(bonus => bonus.Key, bonus => bonus.Value.Name),
            animations = content.Items.Animations,
            placeKinds = content.Places.Kinds.ToDictionary(kind => kind, _ => ""),
            trees = content.Trees.Names.ToDictionary(name => name, _ => ""),
            instances = content.Khorinis.Residents.Where(resident => !resident.IsCustom).DistinctBy(resident => resident.Instance.ToUpperInvariant())
                .ToDictionary(resident => resident.Instance.ToUpperInvariant(), resident => resident.Name),
        };
    }
}
