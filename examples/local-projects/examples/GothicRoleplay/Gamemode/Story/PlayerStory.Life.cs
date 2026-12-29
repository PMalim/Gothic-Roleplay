using GothicRoleplay.Areas;
using GothicRoleplay.Life;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>What dialogues and missions may ask about everyday life.</summary>
    private sealed partial class PlayerStory
    {
        private PlayerLife Life => gamemode.LifeOf(character);

        public int Level => Life.Level;
        public int Points => Life.Points;
        public int FineIn(string community) => Life.FineIn(OrOwn(community));
        public int WageIn(string community) => Life.WageIn(OrOwn(community));
        public bool IsIll => Life.IsIll;
        public bool Rents(string room) => Life.RentedUntil(room, DateTimeOffset.UtcNow) is not null;
        public bool HasHorse => Life.Horse.Length > 0;

        public bool IsOnPatrol => Life.Patrol.Length > 0;
        public int PocketChance => gamemode.PocketChanceOf(player, character, agent);

        public void StartPatrol(string patrol) => gamemode.StartPatrol(player, character, patrol);
        public void PickPocket() => gamemode.PickPocket(player, character, agent);

        public void Earn(int experience) => gamemode.Earn(player, experience);

        public void ChangePoints(int amount) => Life.ChangePoints(amount, DateTimeOffset.UtcNow);

        public void PayWage()
        {
            int gold = Life.TakeWage(Speaker.Community);
            if (gold > 0)
            {
                Give(Gold, gold);
            }
        }

        public bool IsIn(string area) => gamemode.AreaBook.Areas.GetValueOrDefault(area)?.Contains(player.Position) is true;
        public bool AreBeastsHere(string visit) => gamemode.beastVisits.AreHere(visit);
        public int BountiesOf(string visit) => Recall(BeastVisit.BountyFact(visit));

        public void PayBounty(string visit)
        {
            int killed = BountiesOf(visit);
            if (killed == 0 || gamemode.AreaBook.FindVisit(visit) is not { } definition)
            {
                return;
            }

            Forget(BeastVisit.BountyFact(visit));
            if (definition.Gold > 0)
            {
                Give(Gold, definition.Gold * killed);
            }

            if (definition.Reputation > 0)
            {
                ChangeReputation(Speaker.Community, definition.Reputation * killed);
            }
        }

        public void PayFine()
        {
            int fine = Life.FineIn(Speaker.Community);
            if (fine > 0 && gamemode.TryPay(player, fine))
            {
                Life.SetFine(Speaker.Community, 0, DateTimeOffset.UtcNow);
                gamemode.Notify(player, Tr("Your fine is paid."));
            }
        }

        public void Imprison() => gamemode.Imprison(player, character);

        public void Cure()
        {
            Life.Cure();
            gamemode.Notify(player, Tr("You feel better."));
        }

        public void Rent(string room)
        {
            RentRoom rented = Director.Content.Life.Rooms[room];
            Life.Rent(room, rented.Hours, DateTimeOffset.UtcNow);
            gamemode.Notify(player, Tr($"{rented.Name} is yours for {rented.Hours} hours."));
        }

        public void GiveHorse(string npc)
        {
            gamemode.ReturnHorse(player.Id);
            Life.TakeHorse(npc, DateTimeOffset.UtcNow);
            gamemode.Notify(player, Tr($"You have a horse: {gamemode.NameOfHorse(npc)}. It waits in the stable."));
        }

        private string OrOwn(string community) => community.Length > 0 ? community : Speaker.Community;
    }
}
