using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

/// <summary>Healing the unconscious, and telling them from characters that were never played.</summary>
static class RescueChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        ItemBook book = content.Items;
        string[] remedies = [.. book.Items.Where(item => FirstAid.CanTreat(item.Key, item.Value)).Select(item => item.Key)];
        check($"Rescue: healing potions and herbs work ({string.Join(", ", remedies)})",
            new[] { "ITPO_HEALTH_01", "ITPO_HEALTH_02", "ITPO_HEALTH_03", "ITPO_HEALTH_ADDON_04", "ITPL_HEALTH_HERB_01", "ITPL_HEALTH_HERB_02", "ITPL_HEALTH_HERB_03" }
                .All(item => remedies.Contains(item, StringComparer.OrdinalIgnoreCase)));
        check("Rescue: food does not", !remedies.Any(item => item.StartsWith("ITFO", StringComparison.OrdinalIgnoreCase)) && book.Find("ITFO_APPLE") is not null);
        check("Rescue: mana potions and unknown things do not", !FirstAid.CanTreat("ITPO_MANA_01", book.Find("ITPO_MANA_01")) && !FirstAid.CanTreat("ITMI_GOLD", null));

        ItemDefinition Healing(int amount, double percent) => new() { Effects = [new HealthEffect { Amount = amount, Percent = percent }] };
        check("Rescue: the item decides about the health", FirstAid.HealthAfter(Healing(300, 0), 1000) == 300 && FirstAid.HealthAfter(Healing(0, 100), 1000) == 1000);
        check("Rescue: a weak herb gives at least a tenth", FirstAid.HealthAfter(Healing(10, 0), 1000) == 100);
        check("Rescue: never above the maximum, never zero", FirstAid.HealthAfter(Healing(5000, 0), 1000) == 1000 && FirstAid.HealthAfter(Healing(1, 0), 1) == 1);
        check("Rescue: poison does not heal", !FirstAid.CanTreat("ITPO_X", Healing(-10, 0)) && !FirstAid.CanTreat("ITPO_X", Healing(50, -20)));

        PlayerRecord Saved(int health, long seconds) => new() { Key = "k", Nickname = "n", Guild = "", World = "W", Health = health, PlaySeconds = seconds };
        check("Rescue: a new character is not unconscious", Saved(0, 0).IsUntouched);
        check("Rescue: whoever played and has no health is", !Saved(0, 30).IsUntouched && !Saved(500, 0).IsUntouched);
    }
}
