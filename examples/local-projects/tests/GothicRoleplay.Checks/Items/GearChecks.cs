using System.Text.Json;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Items.Gear;
using GothicRoleplay.WorldData;

/// <summary>Weapons, armour and runes with our own numbers.</summary>
static class GearChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        FromGame(content, check);
        Changed(content, check);
        Needs(content, check);
        Blows(check);
        Wrong(check);
    }

    private static ItemDefinition Read(string json) => JsonSerializer.Deserialize<ItemDefinition>(json, Json.Options)!;

    private static void FromGame(BehaviorContent content, Action<string, bool> check)
    {
        GearStats Of(string item) => content.Khorinis.Items[item].Gear!;
        check("Gear: sword", Of("ITMW_SHORTSWORD3") is { Damage: 40, DamageType: DamageKind.Edge } sword && sword.Requires[PlayerAttribute.Strength] == 20);
        check("Gear: bow", Of("ITRW_BOW_L_01") is { Damage: 15, DamageType: DamageKind.Point } bow && bow.Requires[PlayerAttribute.Dexterity] == 10);
        check("Gear: armour", Of("ITAR_PAL_M").Protection == new Protection { Edge = 100, Blunt = 100, Point = 100, Fire = 50, Magic = 25 });
        check("Gear: rune", Of("ITRU_FIREBOLT") is { Damage: 25, Mana: 5, ManaSymbol: "SPL_COST_FIREBOLT", Spell: 19 } rune && rune.Requires[PlayerAttribute.MagicLevel] == 1);
        check("Gear: ring from its description", Of("ITBE_ADDON_LEATHER_01").Against(DamageKind.Point) == 5);
        check("Gear: every weapon has damage", content.Khorinis.Items.Values.Where(item => item.Kind is ItemKind.MeleeWeapon or ItemKind.RangedWeapon).All(item => item.Gear?.Damage > 0));
        check("Gear: food has none", content.Khorinis.Items["ITFO_APPLE"].Gear is null);
        check("Gear: nothing changed at first", content.Gear.IsEmpty);
    }

    private static void Changed(BehaviorContent content, Action<string, bool> check)
    {
        IReadOnlyDictionary<string, ItemInfo> game = content.Khorinis.Items;
        var ours = new Dictionary<string, ItemDefinition>
        {
            ["ITMW_SHORTSWORD3"] = Read("""{ "damage": 60, "requires": { "Strength": 45 }, "value": 900 }"""),
            ["ITAR_PAL_M"] = Read("""{ "protection": { "edge": 150, "point": 20 } }"""),
            ["ITRU_FIREBOLT"] = Read("""{ "damage": 50, "mana": 9 }"""),
            ["ITMW_1H_BAU_AXE"] = Read("""{ "name": "Sierp" }"""),
            ["ITFO_APPLE"] = Read("""{ "value": 99, "requires": { "Strength": 5 } }"""),
        };
        var book = new GearBook(game, ours);
        check("Gear: ours over the game's", book.Find("itmw_shortsword3") is { Ours: { Damage: 60, DamageType: DamageKind.Edge }, Game.Damage: 40 } sword && sword.Ours.Requires[PlayerAttribute.Strength] == 45);
        check("Gear: a name alone changes no numbers", book.Find("ITMW_1H_BAU_AXE") is null);
        check("Gear: food is not worn", book.Find("ITFO_APPLE") is null);
        check("Gear: more and less protection", book.ExtraProtection(["ITAR_PAL_M"], DamageKind.Edge) == 50 && book.ExtraProtection(["ITAR_PAL_M"], DamageKind.Point) == -80 && book.ExtraProtection(["ITFO_APPLE"], DamageKind.Edge) == 0);
        check("Gear: the rune of a spell", book.OfSpell(19, []) is { Item: "ITRU_FIREBOLT", Ours.Mana: 9 } && book.OfSpell(20, []) is null);
        check("Gear: a rune changed to no needs", book.Find("ITRU_FIREBOLT")!.Ours.Requires.Count == 0);

        IReadOnlyDictionary<string, ItemInfo> goods = PricedItems.Of(game, ours);
        check("Gear: our price", goods["itmw_shortsword3"].Value == 900 && goods["ITAR_PAL_M"].Value == game["ITAR_PAL_M"].Value && game["ITMW_SHORTSWORD3"].Value == 500);

        IReadOnlyList<string> lines = GearText.Lines(book.Find("ITMW_SHORTSWORD3")!.Ours, game["ITMW_SHORTSWORD3"].Facts!);
        check("Gear: card", lines.Contains("Damage|60") && lines.Contains("Requires: Strength|45") && lines.Contains("Broń jednoręczna") && !lines.Any(line => line.EndsWith("|40", StringComparison.Ordinal)));
    }

    private static void Needs(BehaviorContent content, Action<string, bool> check)
    {
        IReadOnlyDictionary<string, ItemInfo> game = content.Khorinis.Items;
        int Of(PlayerAttribute attribute, GearBook book, params string[] items) => GearNeeds.Of(attribute, items, game, book);
        check("Gear needs: a sword for the nimble", Of(PlayerAttribute.Dexterity, content.Gear, "ITMW_1H_VLK_SWORD", "ITAR_VLK_M") == 20 && Of(PlayerAttribute.Strength, content.Gear, "ITMW_1H_VLK_SWORD") == 0);
        check("Gear needs: nothing worn, nothing needed", Of(PlayerAttribute.Dexterity, content.Gear) == 0 && Of(PlayerAttribute.Dexterity, content.Gear, "NO_SUCH_ITEM") == 0);
        var harder = new GearBook(game, new Dictionary<string, ItemDefinition> { ["ITMW_1H_VLK_SWORD"] = Read("""{ "requires": { "Dexterity": 35 } }""") });
        var easier = new GearBook(game, new Dictionary<string, ItemDefinition> { ["ITMW_1H_VLK_SWORD"] = Read("""{ "requires": { "Dexterity": 5 } }""") });
        check("Gear needs: the higher of the game's and ours", Of(PlayerAttribute.Dexterity, harder, "ITMW_1H_VLK_SWORD") == 35 && Of(PlayerAttribute.Dexterity, easier, "ITMW_1H_VLK_SWORD") == 20);
    }

    private static Blow Hit(int reported, int game = 40, int ours = 40, int gameProtection = 30, int ourProtection = 30, bool canGlance = true, DamageKind? kind = null) => new()
    {
        Reported = reported,
        Kinds = [DamageKind.Edge],
        NewKind = kind,
        Attribute = 50,
        GameDamage = game,
        OurDamage = ours,
        GameProtection = against => against == DamageKind.Edge ? gameProtection : 0,
        OurProtection = against => against == DamageKind.Edge ? ourProtection : 0,
        CanGlance = canGlance,
    };

    private static void Blows(Action<string, bool> check)
    {
        check("Blow: nothing changed", Hit(37).Corrected() == 37);
        check("Blow: critical with a better sword", Hit(60, ours: 70).Corrected() == 90);
        check("Blow: glancing with a better sword", Hit(5, ours: 70).Corrected() == 8);
        check("Blow: better armour", Hit(60, ourProtection: 50).Corrected() == 40);
        check("Blow: armour that takes all", Hit(60, ourProtection: 500).Corrected() == 5);
        check("Blow: a beast never glances", Hit(5, ours: 70, canGlance: false).Corrected() == 35);
        check("Blow: another kind of damage", Hit(60, kind: DamageKind.Fire).Corrected() == 90);
        check("Blow: a fall is not ours", (Hit(60, ours: 70) with { Kinds = [] }).Corrected() == 60);
        check("Blow: kinds from the game", DamageKinds.In(4 | 32).SequenceEqual([DamageKind.Edge, DamageKind.Magic]) && DamageKinds.IndexOf(DamageKind.Point) == 6 && DamageKinds.IndexOf(DamageKind.Blunt) == 1);
    }

    private static void Wrong(Action<string, bool> check)
    {
        foreach (string json in new[] { """{ "damage": -1 }""", """{ "value": -5 }""", """{ "protection": { "fire": -1 } }""", """{ "mana": 99999 }""" })
        {
            bool isRefused = false;
            try
            {
                Read(json).Check("x", new ItemBook());
            }
            catch (InvalidDataException)
            {
                isRefused = true;
            }

            check($"Gear: refuses {json}", isRefused);
        }
    }
}
