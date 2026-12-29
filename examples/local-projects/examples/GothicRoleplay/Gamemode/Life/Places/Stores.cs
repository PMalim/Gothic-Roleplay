using System.Globalization;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Chests of farms, towns and camps, and hoards in lairs. Friends of the owner use them; anybody else steals.</summary>
public sealed partial class Gamemode
{
    private const string ChestPlace = "chest:";

    private StoreKeeper? storeKeeper;

    private StoreKeeper StoreKeeper => storeKeeper ??= new StoreKeeper(chests);

    /// <param name="place">Where the chest stands, as the client says: "x,y,z" in cm.</param>
    private void UseChest(Player player, string place)
    {
        float[] at = [.. place.Split(',').Select(number => float.TryParse(number, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out float value) ? value : float.NaN)];
        if (at.Length != 3 || at.Any(float.IsNaN))
        {
            return;
        }

        StoreBook stores = director.Content.Stores;
        var position = new Position(at[0], at[1], at[2]);
        if (stores.SpotAt(position) is { } id && LifeBook.Spots.TryGetValue(id, out Spot? spot))
        {
            if (IsAt(player, spot))
            {
                UseSpot(player, id, spot);
            }

            return;
        }

        if (stores.At(position) is not { } store)
        {
            Notify(player, Tr("This chest cannot be opened."));
        }
        else if (IsAt(player, store.Place, store.Reach))
        {
            UseStore(player, store);
        }
    }

    private void UseStore(Player player, Store store)
    {
        if (!isLifeLoaded)
        {
            Notify(player, Tr("The server is still reading its books. Try again in a moment."));
            return;
        }

        if (store.Contents.Pack.Length > 0 && packs.AliveIn(store.Contents.Pack) > 0)
        {
            Notify(player, Tr("Not while its guardians live."));
            return;
        }

        foreach ((string item, int amount) in StoreKeeper.Refill(store, server.Clock.Elapsed, Random.Shared.NextDouble))
        {
            this.store?.SaveChest(ChestBook.Store(store.Id), item, amount);
        }

        if (StoreKeeper.IsLocked(store) && !IsTrusted(player, store))
        {
            Open(player, new LockWindow(this, player, store));
            return;
        }

        OpenStore(player, store);
    }

    private void OpenStore(Player player, Store store)
    {
        if (!IsTrusted(player, store) && StoreKeeper.Open(store))
        {
            using var _ = causes.Begin("treasure", store.Id);
            Earn(player, store.Contents.Experience);
            SaveNow(player);
        }

        Open(player, new StoreWindow(this, player, store));
    }

    /// <summary>Only friends of the community may use its chests.</summary>
    private bool IsTrusted(Player player, Store store) =>
        store.Owner.Length > 0
        && TryCharacter(player, out PlayerCharacter? character)
        && director.StandingIn(store.Owner, character.Nickname).Attitude == Attitude.Friend;

    /// <summary>Somebody of the owner's people is awake nearby: they shout, fine the thief and the whole community attacks.</summary>
    private bool IsCaught(Player player, Store store)
    {
        TheftRules rules = LifeBook.Rules.Theft;
        return store.Owner.Length > 0
            && TryCharacter(player, out PlayerCharacter? character)
            && CatchCrime(player, character, store.Owner, rules.Hearing, rules.LockFine, Tr("Get away from that chest! Thief!"));
    }

    /// <summary>The nearest witness shouts and fines the player, the community thinks worse of them and attacks at once.</summary>
    /// <returns>False: nobody has seen it.</returns>
    private bool CatchCrime(Player player, PlayerCharacter character, string community, double radius, int fine, string shout)
    {
        if (WitnessOf(community, player.Position, radius: radius) is not { } witness)
        {
            return false;
        }

        // One crime is one fine, also when the player goes on during the fight.
        if (director.StandingIn(community, character.Nickname).Attitude != Attitude.Attack)
        {
            using var _ = causes.Begin("crime", witness.Key);
            Settings settings = director.Content.Settings;
            int affinity = LifeBook.Rules.Theft.Affinity;
            character.Relations.Reward(director.IdentityOf(witness), affinity, (int)(affinity * settings.Relations.CommunityShare), settings);
            if (HasLaw(community))
            {
                Accuse(player, community, fine, witness, shout);
            }
            else
            {
                director.Say(witness, shout, WitnessLine);
            }

            SaveNow(player);
        }

        director.Provoke(witness, player);
        return true;
    }

    private string OwnerLabel(Store store) => director.Content.Settings.Communities[store.Owner].Label;
}
