using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Own horses: bought in a dialogue, kept and fed in the stable, ridden only by the owner.</summary>
public sealed partial class Gamemode
{
    private const double StableYard = 1500;

    private readonly Dictionary<PlayerId, NpcAgent> horses = [];

    private void StartStables() => server.Events.CharacterDied.Subscribe(e =>
    {
        if (e.Victim is not Npc dead || director.AgentOf(dead) is not { } horse)
        {
            return;
        }

        foreach ((PlayerId id, _) in horses.Where(owned => owned.Value == horse).ToArray())
        {
            horses.Remove(id);
            if (server.Players.FirstOrDefault(player => player.Id == id) is { } owner && LifeOf(owner) is { } life)
            {
                life.LoseHorse();
                Notify(owner, Tr("Your horse is dead."));
                SaveNow(owner);
            }
        }
    });

    private string NameOfHorse(string npc) => director.Content.Khorinis.Find(npc)?.Name ?? Tr("Horse");

    private bool IsSomebodyElses(NpcAgent horse, Player player) => horses.Any(owned => owned.Value == horse && owned.Key != player.Id);

    private void ReturnHorse(PlayerId player)
    {
        if (!horses.Remove(player, out NpcAgent? horse) || !director.Agents.Contains(horse))
        {
            return;
        }

        if (rides.Values.FirstOrDefault(ride => ride.Agent == horse) is { } ride)
        {
            Release(ride, beside: false);
        }

        director.Despawn(horse);
    }

    private void TakeHorseOut(Player player, PlayerLife life, Spot stable)
    {
        if (life.IsHorseHungry(DateTimeOffset.UtcNow))
        {
            Notify(player, Tr("The horse is too hungry to go anywhere. Feed it first."));
            return;
        }

        if (director.Content.Khorinis.Find(life.Horse) is not { } resident)
        {
            return;
        }

        ReturnHorse(player.Id);
        NpcAgent horse = director.Summon(resident, stable.Exit!.ToPosition());
        horse.StaysDead = true;
        horses[player.Id] = horse;
        Notify(player, Tr("Your horse is waiting outside. Left Ctrl: get on."));
    }

    private bool IsHorseBack(Player player, Spot stable) =>
        horses.TryGetValue(player.Id, out NpcAgent? horse) && Flat(horse.Position, stable.Position) <= StableYard;

    private sealed class StableWindow(Gamemode gamemode, Player player, string spot) : LifeWindow(gamemode, player, spot)
    {
        public override string Id => "stable";

        public override void Show()
        {
            if (Gamemode.LifeOf(Player) is not { Horse.Length: > 0 } life)
            {
                Send(Tr("Stable"), Tr("You have no horse of your own. Ask the people of the farm whether they have one for sale."), [], []);
                return;
            }

            bool isHungry = life.IsHorseHungry(DateTimeOffset.UtcNow);
            bool isOut = Gamemode.horses.ContainsKey(Player.Id);
            string state = isHungry ? Tr("Hungry. It will not go out until it eats.") : isOut ? Tr("It is outside.") : Tr("Fed and rested.");
            Send(
                Tr("Stable"),
                "",
                [new LifeRow("horse", Gamemode.NameOfHorse(life.Horse), state, [])],
                [
                    isOut ? new LifeButton("return", Tr("Give it back")) : new LifeButton("out", Tr("Take it out")),
                    new LifeButton("feed", Tr($"Feed ({string.Join(", ", Gamemode.LifeBook.Rules.Stable.Food.Select(Gamemode.TitleOf))})")),
                ]);
        }

        public override void Act(string action, string key, string[] values)
        {
            if (Gamemode.LifeOf(Player) is not { Horse.Length: > 0 } life || !Gamemode.LifeBook.Spots.TryGetValue(Spot, out Spot? stable))
            {
                return;
            }

            switch (action)
            {
                case "out":
                    Gamemode.TakeHorseOut(Player, life, stable);
                    break;

                case "return" when Gamemode.IsHorseBack(Player, stable):
                    Gamemode.ReturnHorse(Player.Id);
                    break;

                case "return":
                    Gamemode.Notify(Player, Tr("Bring the horse closer."));
                    break;

                case "feed":
                    Feed(life);
                    break;
            }
        }

        private void Feed(PlayerLife life)
        {
            string? food = Gamemode.LifeBook.Rules.Stable.Food.Find(item => Gamemode.AmountOf(Player, item) > 0);
            if (food is null || !Gamemode.ledgers[Player.Id].TryTake(food, 1))
            {
                Gamemode.Notify(Player, Tr("You have nothing the horse would eat."));
                return;
            }

            Player.Inventory.Remove(new ItemInstance(food), 1);
            life.FeedHorse(DateTimeOffset.UtcNow);
            Gamemode.SaveNow(Player);
        }
    }
}
