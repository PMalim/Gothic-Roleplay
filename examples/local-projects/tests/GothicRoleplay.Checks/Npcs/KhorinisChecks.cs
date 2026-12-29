using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>People of the island, vendettas and prices.</summary>
internal static class KhorinisChecks
{
    public static void Run(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        Island(content, registry, Check);
    }

    private static void Island(BehaviorContent content, NodeRegistry registry, CheckThat Check)
    {
        KhorinisMap map = content.Khorinis;
        string[] groups = ["FAC_KHORINIS", "FAC_LOBART", "FAC_AKIL", "FAC_ONAR", "FAC_BENGAR", "FAC_SEKOB", "FAC_TAVERN", "FAC_MONASTERY", "FAC_WATER_MAGES", "FAC_HUNTERS", "FAC_THIEVES", "FAC_DEXTER", "FAC_BANDITS", "FAC_WANDERERS"];
        string CommunityOf(string faction) => content.Settings.Communities.FirstOrDefault(c => c.Value.Factions.Contains(faction)).Key ?? "";
        foreach (string group in groups)
            Check($"khorinis: {group} has people", map.Residents.Any(r => CommunityOf(r.Faction) == group));
        Check("khorinis: whole island", map.Residents.Count > 300 && map.Residents.Where(r => !r.IsBeast).All(r => CommunityOf(r.Faction).Length > 0));
        Check("khorinis: unique keys", map.Residents.Select(r => r.Key).Distinct().Count() == map.Residents.Count);
        foreach ((string who, string faction) in new[] { ("bau_950_lobart", "FAC_LOBART"), ("bau_940_akil", "FAC_AKIL"), ("bau_900_onar", "FAC_ONAR"), ("sld_800_lee", "FAC_MERCENARIES"), ("vlk_412_harad", "FAC_VILLAGERS"), ("pal_200_hagen", "FAC_PALADINS"), ("kdf_500_pyrokar", "FAC_MONASTERY"), ("bdt_1060_dexter", "FAC_DEXTER") })
            Check($"khorinis: {who} -> {faction}", map.Find(who)?.Faction == faction, map.Find(who)?.Faction ?? "missing");

        foreach (Resident resident in map.Residents)
        {
            NpcSpec spec = ResidentFactory.Create(resident, content.Blocks);
            try { new TreeBuilder(registry, content.Trees).Build(CharacterTree.Compose(spec, content.Blocks), CharacterTree.Scope(spec, content.Blocks)); }
            catch (TreeDefinitionException error) { Check($"khorinis: {resident.Key} builds", false, error.Message); }
            if (resident.Behaviors.Count == 0) Check($"khorinis: {resident.Key} has behaviours", false);
            for (int minute = 0; minute < 1440; minute += 30)
                if (resident.TaskAt(minute) is null) Check($"khorinis: {resident.Key} idle at {minute}", false);
        }

        foreach (int hour in new[] { 2, 8, 12, 19 })
            foreach (Resident one in map.Residents.Where(resident => resident.IsPlaced))
                foreach (Resident other in map.Residents.Where(resident => resident.IsPlaced))
                    if (content.Settings.Factions[one.Faction].GetValueOrDefault(other.Faction) == Relation.Hostile && one.TaskAt(hour * 60).Position.DistanceTo(other.TaskAt(hour * 60).Position).Centimeters < 1500)
                        Check($"khorinis: {one.Key} next to an enemy {other.Key} at {hour}", false);
        Resident harad = map.Find("vlk_412_harad")!;
        Check("khorinis: Harad's day", harad.TaskAt(2 * 60).IsSleep && harad.TaskAt(12 * 60).Do.Exists(step => step.Mob == "BSANVIL"));

        var guilty = new PlayerRelations([], new Dictionary<string, int>(), ["FAC_AKIL"]);
        guilty.SwearVendetta("fac_akil");
        Check("vendetta: only that group", guilty.HasVendetta("FAC_AKIL") && !guilty.HasVendetta("FAC_ONAR") && guilty.Vendettas.Count == 1);
        guilty.Forgive();
        Check("vendetta: forgiven", guilty.Vendettas.Count == 0);

        TradeRules trade = content.Settings.Trade;
        foreach (int value in new[] { 1, 3, 20, 500 })
            foreach (bool friend in new[] { false, true })
                Check($"trade: no profit from buying and selling {value} {friend}", trade.PriceToSell("ITMW_X", value, friend, OriginPerks.None) <= trade.PriceToBuy(value, friend, OriginPerks.None));
        Check("trade: friends pay less", trade.PriceToBuy(100, true, OriginPerks.None) < trade.PriceToBuy(100, false, OriginPerks.None) && trade.PriceToSell("ITMW_X", 100, true, OriginPerks.None) > trade.PriceToSell("ITMW_X", 100, false, OriginPerks.None));
        Check("trade: gold and arrows are not bought, food is", trade.PriceToSell("ITMI_GOLD", 100, true, OriginPerks.None) == 0 && trade.PriceToSell("ITRW_ARROW", 100, true, OriginPerks.None) == 0 && trade.PriceToSell("ITFO_APPLE", 100, true, OriginPerks.None) > 0);
    }
}
