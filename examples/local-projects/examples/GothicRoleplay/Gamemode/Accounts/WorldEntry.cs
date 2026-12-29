using GothicOnline.Api;
using GothicRoleplay.Accounts;
using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;
using GothicRoleplay.Players.Diary;
using GothicRoleplay.Players.Looks;
using GothicRoleplay.Prologue;

namespace GothicRoleplay;

/// <summary>Entering with the chosen character: name, body, inventory and place from the save.</summary>
public sealed partial class Gamemode
{
    /// <summary>How long the client has to put on the saved gear; before that we save what the database had.</summary>
    private static readonly TimeSpan GearSettles = TimeSpan.FromSeconds(5);

    private void ChooseCharacter(Player player, string key)
    {
        if (!TryLobby(player, out LobbySession? session) || session.Account is null || session.Find(key) is not { } owned)
        {
            return;
        }

        if (owned.Look is null)
        {
            RefuseCharacter(player, Tr("This character has no look yet."));
            return;
        }

        if (bans.Find(TraceOf(player) with { Key = key }, DateTimeOffset.Now) is { } ban)
        {
            player.Kick(TextOf(ban));
            return;
        }

        if (editedKeys.Contains(key))
        {
            RefuseCharacter(player, Tr("An administrator is changing this character. Try again in a moment."));
            return;
        }

        session.Entering = key;
        Work(player, session, text => RefuseCharacter(player, text), async () =>
        {
            PlayerRecord? record;
            try
            {
                record = await store!.Load(key);
            }
            finally
            {
                session.Entering = "";
            }

            if (!IsWaiting(player, session))
            {
                return null;
            }

            if (record is null)
            {
                return Tr("This character no longer exists.");
            }

            bool isNew = record.Home is null && director.Content.Prologue.IsPlayed;
            return isNew ? EnterPrologue(player, session, owned, record) : EnterWorld(player, session, owned, record);
        });
    }

    private string? EnterWorld(Player player, LobbySession session, OwnedCharacter owned, PlayerRecord record, Origin? origin = null)
    {
        player.Name = owned.Name;
        if (player.Name != owned.Name)
        {
            return Tr("Somebody on the server is using this name now.");
        }

        lobby.Remove(player.Id);
        var character = new PlayerCharacter(owned.Key, owned.Name)
        {
            AccountId = session.Account!.Id,
            Look = owned.Look,
            CountedAt = server.Clock.Elapsed,
            Diary = new PlayerDiary(causes),
        };

        characters[player.Id] = character;
        PrepareBody(player);
        player.VirtualWorld = new VirtualWorldId(0);
        ShowLook(player, character);
        PreparePlayer(player);
        Introduce(player, character.Key);
        Restore(player, character, record);
        if (origin is null)
        {
            // Whoever entered without the prologue does not get it later.
            character.Home ??= "";
            if (record.Inventory is { } saved)
            {
                TakeInventory(player, character, saved);
                OpenDiary(player, character);
            }
            else
            {
                OpenDiary(player, character);
                using var _ = causes.Begin("start");
                TakeInventory(player, character, StartInventoryOf(owned.Look!.IsFemale));
            }
        }
        else
        {
            OpenDiary(player, character);
            using var _ = causes.Begin("start", origin.CallingId);
            TakeOrigin(player, character, origin);
        }

        server.Network.Send(player, new WorldEnteredMessage((byte)server.Time.Hour, (byte)server.Time.Minute));
        Welcome(player);
        EnterLife(player);
        return null;
    }

    private PlayerInventory StartInventoryOf(bool isFemale) => StartKit.Of(director.Content.Settings.StartItems, isFemale);

    private void TakeInventory(Player player, PlayerCharacter character, PlayerInventory inventory)
    {
        untracked.Remove(player.Id);
        ledgers[player.Id] = LedgerOf(character);
        foreach ((string item, int amount) in inventory.Items)
        {
            GiveItem(player, item, amount);
        }

        GearSlots.PutOn(player, inventory);
        character.Gear = inventory.Gear;
        character.GearSettlesAt = server.Clock.Elapsed + GearSettles;
    }

    private PlayerInventory? InventoryOf(Player player, PlayerCharacter character)
    {
        if (!ledgers.TryGetValue(player.Id, out ItemLedger? ledger))
        {
            return null;
        }

        RememberGear(player, character);
        return new PlayerInventory(ledger.Items.ToDictionary(item => item, ledger.AmountOf), character.Gear);
    }

    private static void ShowLook(Player player, PlayerCharacter character)
    {
        if (character.Look is { } look)
        {
            ShowLook(player, look);
        }
    }

    private static void ShowLook(Player player, CharacterLook look)
    {
        float height = look.Height / 100f;
        player.SetVisual(new PlayerVisual(look.Body, look.Skin, look.Head, look.Face, 0, 0), player.Equipment.Armor);
        player.Scale = new Scale3(height, height, height);
        player.Fatness = look.Build / 100f;
        if (look.IsFemale)
        {
            player.ApplyOverlay(new MdsName(CharacterLook.FemaleOverlay));
        }
        else
        {
            player.RemoveOverlay(new MdsName(CharacterLook.FemaleOverlay));
        }
    }
}
