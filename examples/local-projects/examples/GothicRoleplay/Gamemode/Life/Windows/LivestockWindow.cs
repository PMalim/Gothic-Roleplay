using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>An animal of a farm: food from the bag, leading it and killing it.</summary>
    private sealed class LivestockWindow(Gamemode gamemode, Player player, NpcAgent beast, string owner) : LifeWindow(gamemode, player, "")
    {
        public override string Id => "livestock";

        public override bool IsAtPlace => beast.IsAlive && beast.Position.DistanceTo(Player.Position).Centimeters <= DialogueRange;

        private LivestockRules Rules => Gamemode.Livestock;

        private bool IsHungry => Gamemode.herd.IsHungry(beast, Gamemode.server.Clock.Elapsed, TimeSpan.FromMinutes(Rules.HungryAfterMinutes));

        private bool FollowsMe => Gamemode.herd.LeaderOf(beast) == Player.Id;

        private Standing Standing => Gamemode.TryCharacter(Player, out PlayerCharacter? character)
            ? Gamemode.director.StandingIn(owner, character.Nickname)
            : new Standing(0, Attitude.Neutral);

        public override void Show()
        {
            Standing standing = Standing;
            Send(beast.Name, string.Join(' ', Lines(standing)), Foods(standing), Buttons(standing));
        }

        private IEnumerable<string> Lines(Standing standing)
        {
            yield return Tr($"It belongs to: {Gamemode.director.Content.Settings.Communities[owner].Label}.");
            yield return IsHungry ? Tr("It looks hungry.") : Tr("It has eaten.");
            if (!FollowsMe && !Rules.MayTake(standing))
            {
                yield return Tr($"They will let you take it once they know you better (reputation {Rules.TakeAt}).");
            }

            if (!LivestockRules.MayKill(standing))
            {
                yield return Tr("Only their friend may kill it. Anybody else will be attacked.");
            }
        }

        private IEnumerable<LifeRow> Foods(Standing standing)
        {
            if (!IsHungry || !LivestockRules.MayFeed(standing))
            {
                return [];
            }

            return Rules.Food
                .Select(food => (Item: food, Amount: Gamemode.AmountOf(Player, food)))
                .Where(food => food.Amount > 0)
                .Select(food => new LifeRow(food.Item, $"{Gamemode.TitleOf(food.Item)} x{food.Amount}", Tr("You have it with you"), [new("feed", Tr("Feed"))], food.Item, food.Amount));
        }

        private IEnumerable<LifeButton> Buttons(Standing standing)
        {
            if (FollowsMe)
            {
                yield return new LifeButton("release", Tr("Let it go"));
            }
            else if (Rules.MayTake(standing))
            {
                yield return new LifeButton("lead", Tr("Take it with you"));
            }

            yield return new LifeButton("kill", Tr("Kill"));
        }

        public override void Act(string action, string key, string[] values)
        {
            switch (action)
            {
                case "feed" when LivestockRules.MayFeed(Standing):
                    Gamemode.FeedLivestock(Player, beast, owner, key);
                    return;

                case "lead" when Rules.MayTake(Standing):
                    Gamemode.CloseWindow(Player);
                    Gamemode.Lead(Player, beast);
                    return;

                case "release" when FollowsMe:
                    Gamemode.CloseWindow(Player);
                    Gamemode.LetGo(beast);
                    return;

                case "kill":
                    Gamemode.CloseWindow(Player);
                    Gamemode.Slaughter(Player, beast);
                    return;
            }
        }
    }
}
