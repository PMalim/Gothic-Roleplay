using GothicOnline.Api;
using GothicRoleplay.Life;

namespace GothicRoleplay;

/// <summary>Wild animals around the farm and what a hunter takes from them.</summary>
public sealed partial class Gamemode
{
    private BeastPacks packs = null!;

    private void StartHunts()
    {
        FindHeights();
        packs = new BeastPacks(director, () => heights.Value);
        editor?.Use(packs);
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Killer is Player hunter && e.Victim is Npc dead && director.AgentOf(dead) is { } beast)
            {
                TakePrey(hunter, beast);
            }
        });
        server.Events.Tick.Subscribe(e => packs.Update(e.Elapsed));
    }

    private void TakePrey(Player hunter, NpcAgent beast)
    {
        CountWanted(hunter, beast);
        if (LifeBook.PreyOf(beast.Key, beast.Spec.Instance.Value) is not { } prey)
        {
            return;
        }

        using var _ = causes.Begin("prey", beast.Key);
        Earn(hunter, prey.Experience);
        CountHunt(hunter, prey.Experience);
        Position place = beast.Position;
        foreach (LootItem item in LootFor(hunter, prey.Loot))
        {
            var at = new Position(place.X + Random.Shared.Next(-70, 71), place.Y + 30, place.Z + Random.Shared.Next(-70, 71));
            try
            {
                GroundItem left = server.GroundItems.Create(new ItemInstance(item.Item), at, hunter.World, item.Amount, physicsEnabled: true);
                RememberOrigin(left, "prey", beast.Key);
            }
            catch (GothicApiException error)
            {
                server.Log($"Hunting: {item.Item} was not created: {error.Message}");
            }
        }
    }
}
