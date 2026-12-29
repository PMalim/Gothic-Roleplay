using GothicRoleplay.Building;
using System.Text.Json;
using GothicRoleplay.Characters;
using GothicRoleplay.Storage;

namespace GothicRoleplay.Generation;

/// <summary>Reads all files of the content and checks them together.</summary>
public sealed partial class BehaviorContent
{
    public static BehaviorContent Load(string directory) => Load(ContentSet.FromDirectory(directory));

    public static BehaviorContent Load(ContentSet source)
    {
        T Read<T>(string file) where T : new()
        {
            string text = source.Find(file) ?? throw new InvalidDataException(Tr($"behaviors/{file} is missing."));
            try { return JsonSerializer.Deserialize<T>(text, Json.Options) ?? new T(); }
            catch (JsonException error) { throw new InvalidDataException($"behaviors/{file}: {error.Message}", error); }
        }

        Settings settings = Read<Settings>("settings.json");
        foreach (StartItem item in settings.StartItems)
        {
            if (item.Item.Length == 0 || item.Amount <= 0)
            {
                throw new InvalidDataException(Tr($"settings.json, startItems: '{item.Item}' x {item.Amount} is not correct."));
            }
        }

        CheckCommunities(settings);
        settings.Stamina.Check();
        settings.Bed.Check();
        settings.Greetings.Check();
        settings.Rescue.Check();
        if (settings.ChaseRadius <= 0 || settings.ChaseSeconds <= 0 || settings.ChaseRestSeconds < 0)
        {
            throw new InvalidDataException(Tr("settings.json: chaseRadius and chaseSeconds must be greater than 0, and chaseRestSeconds not negative."));
        }

        if (settings.AttackersAtOnce < 1)
        {
            throw new InvalidDataException(Tr("settings.json: attackersAtOnce must be at least 1."));
        }

        if (settings.HelpersAtOnce < 0 || settings.AlarmRadius < 0)
        {
            throw new InvalidDataException(Tr("settings.json: helpersAtOnce and alarmRadius must not be negative."));
        }

        if (settings.DefaultGuild.Length > 0 && !settings.Guilds.ContainsKey(settings.DefaultGuild))
            throw new InvalidDataException(Tr($"settings.json: defaultGuild '{settings.DefaultGuild}' is not in guilds."));

        PlaceBook places = PlaceBook.Load(source);
        WorldData.KhorinisMap khorinis = WorldData.KhorinisMap.Load(source);
        var items = GothicRoleplay.Items.ItemBook.Load(source);
        // Before the edits: an item known only from a mistyped edit must not count as known.
        HashSet<string> knownItems = ItemsOf(khorinis, items);
        IReadOnlyDictionary<string, WorldData.ResidentEdit> edits = WorldData.ResidentEdits.Load(source);
        WorldData.ResidentEdits.Apply(edits, khorinis);
        var groups = Read<WorldData.GroupRules>(WorldData.GroupRules.FileName);
        Npcs.NpcBook npcs = GothicRoleplay.Npcs.NpcBook.Load(source);
        khorinis.Residents.AddRange(npcs.Residents(khorinis).ToArray());
        BlockBook blocks = BlockBook.Load(source);
        CheckResidents(khorinis, groups, settings, blocks);
        var dialogues = Read<GothicRoleplay.Dialogues.DialogueBook>(GothicRoleplay.Dialogues.DialogueBook.FileName);
        var missions = Read<GothicRoleplay.Missions.MissionBook>(GothicRoleplay.Missions.MissionBook.FileName);
        var markets = Read<Trading.MarketBook>(Trading.MarketBook.FileName);
        var life = Read<Life.LifeBook>(GothicRoleplay.Life.LifeBook.FileName);
        // Content saved before areas existed does not have the file.
        var areas = source.Find(GothicRoleplay.Areas.AreaBook.FileName) is null ? new Areas.AreaBook() : Read<Areas.AreaBook>(GothicRoleplay.Areas.AreaBook.FileName);
        areas.Link(missions);
        var built = source.Find(BuiltBook.FileName) is null ? new BuiltBook() : Read<BuiltBook>(BuiltBook.FileName);
        Named(BuiltBook.FileName, built.Check);
        IReadOnlyDictionary<string, WorldData.ItemInfo> goods = WorldData.PricedItems.Of(khorinis.Items, items.Items);
        Named(Trading.MarketBook.FileName, () => markets.Check(goods));
        var catalog = new Rules.RuleCatalog
        {
            Items = knownItems,
            Missions = missions.Missions.Keys,
            Communities = settings.Communities.Keys,
            Guilds = settings.Guilds.Keys,
            Npcs = [.. khorinis.Residents.Select(resident => resident.Key)],
            Markets = markets.Markets.Keys,
            Rooms = life.Rooms.Keys,
            Patrols = life.Patrols.Keys,
            Areas = areas.Areas.Keys,
            Visits = [.. areas.Visits.Select(visit => visit.Id)],
            Dialogues = dialogues.Dialogues.Keys,
            Book = items,
        };
        CheckLeaders(settings, catalog, khorinis);
        Named(GothicRoleplay.Life.LifeBook.FileName, () => life.Check(catalog, blocks));
        Named(GothicRoleplay.Areas.AreaBook.FileName, () => areas.Check(catalog, blocks));
        Named(Trading.MarketBook.FileName, () => markets.CheckLinks(missions.Fields.Keys, settings.Communities.Keys));
        WorldData.ResidentEdits.Check(edits, catalog, blocks.Professions.Keys, settings.Factions.Keys);
        npcs.Check(catalog, blocks.Professions.Keys, settings.Factions.Keys, [.. settings.Communities.Values.SelectMany(community => community.Factions)]);
        var prologue = Read<Prologue.PrologueBook>(GothicRoleplay.Prologue.PrologueBook.FileName);
        Named(GothicRoleplay.Prologue.PrologueBook.FileName, () => prologue.Check(catalog));
        TreeLibrary trees = TreeLibrary.Load(source);
        CheckBehaviors(new BehaviorCheck(blocks, catalog, [.. trees.Names], [.. places.All.Select(place => place.Id)]), khorinis);
        string[] targets = [.. blocks.Professions.Keys, .. settings.Factions.Keys];
        Named(GothicRoleplay.Missions.MissionBook.FileName, () => GothicRoleplay.Missions.MissionCheck.Demand(missions, catalog, targets));
        Named(GothicRoleplay.Dialogues.DialogueBook.FileName, () => GothicRoleplay.Dialogues.DialogueCheck.Demand(dialogues, catalog, [.. targets, .. settings.Communities.Keys]));

        return new BehaviorContent
        {
            Source = source,
            Settings = settings,
            Blocks = blocks,
            Routines = RoutineBook.Load(source),
            Places = places,
            Khorinis = khorinis,
            Groups = groups,
            Dialogues = dialogues,
            Missions = missions,
            Markets = markets,
            Life = life,
            Areas = areas,
            Built = built,
            Prologue = prologue,
            Items = items,
            Goods = goods,
            Gear = new Items.Gear.GearBook(khorinis.Items, items.Items),
            Npcs = npcs,
            Catalog = catalog,
            Stations = GothicRoleplay.Items.StationMap.Load(source, built),
            Stores = new Life.StoreBook(
                life,
                GothicRoleplay.Life.ChestMap.Load(source),
                built,
                place => Relations.Territories.Find(settings.Communities, place, areas: areas),
                knownItems.Contains),
            Trees = trees,
        };
    }
}
