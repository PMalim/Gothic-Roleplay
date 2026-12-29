using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Stamina of players: costs from settings.json, rest and the bar on the screen.</summary>
public sealed partial class Gamemode
{
    private static string TooTired => Tr("You are too tired. Rest or eat something.");
    private static readonly TimeSpan StaminaPeriod = TimeSpan.FromMilliseconds(500);

    private readonly Dictionary<PlayerId, StaminaMessage> shownStamina = [];
    private TimeSpan staminaAt;

    private StaminaRules StaminaRules => director.Content.Settings.Stamina;

    private void StartStamina()
    {
        server.Network.Register<StaminaMessage>();
        staminaAt = server.Clock.Elapsed;
        server.Events.Tick.Subscribe(e =>
        {
            if (e.Elapsed - staminaAt >= StaminaPeriod)
            {
                UpdateStamina((e.Elapsed - staminaAt).TotalSeconds);
                staminaAt = e.Elapsed;
            }
        });
        server.Events.PlayerDisconnected.Subscribe(e => shownStamina.Remove(e.Player.Id));
    }

    private void UpdateStamina(double seconds)
    {
        foreach (Player player in server.Players)
        {
            if (!TryCharacter(player, out PlayerCharacter? character))
            {
                continue;
            }

            Stamina stamina = StaminaOf(character);
            stamina.Limit(MaxStaminaOf(character));
            PlayerSheet? sheet = sheets.GetValueOrDefault(player.Id);
            ItemUse? use = sheet?.Use;
            bool isWorking = use?.Order is not null || use?.Job is not null || use?.Site is not null;
            if (!isWorking && !player.IsDead)
            {
                stamina.Rest(seconds, StaminaRules.PerSecond * LifeOf(character).Rest);
            }

            // A bonus helps also during work.
            if (sheet is not null && !player.IsDead)
            {
                stamina.Change(sheet.Bonuses.StaminaPerSecond * seconds);
            }

            ShowStamina(player, stamina);
        }
    }

    private Stamina StaminaOf(PlayerCharacter character) =>
        character.Stamina ??= new Stamina(MaxStaminaOf(character), MaxStaminaOf(character));

    private double MaxStaminaOf(PlayerCharacter character) =>
        Math.Max(1, StaminaRules.Max + director.Content.Prologue.PerksOf(character.Home).Stamina);

    private double MaxStaminaOf(Player player) =>
        TryCharacter(player, out PlayerCharacter? character) ? MaxStaminaOf(character) : StaminaRules.Max;

    private double EffortOf(Player player, RecipeDefinition recipe) => StaminaRules.CostOf(recipe) * PerksOf(player).WorkCost;

    private bool HasStamina(Player player, double amount) =>
        !TryCharacter(player, out PlayerCharacter? character) || StaminaOf(character).Has(amount);

    private bool TrySpendStamina(Player player, double amount)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return true;
        }

        Stamina stamina = StaminaOf(character);
        bool isSpent = stamina.TrySpend(amount, StaminaRules.RestAfterSeconds);
        ShowStamina(player, stamina);
        return isSpent;
    }

    private void ChangeStamina(Player player, double amount)
    {
        if (TryCharacter(player, out PlayerCharacter? character))
        {
            StaminaOf(character).Change(amount);
            ShowStamina(player, StaminaOf(character));
        }
    }

    private void ShowStamina(Player player, Stamina stamina)
    {
        var message = new StaminaMessage((int)Math.Round(stamina.Value), (int)Math.Round(stamina.Maximum));
        if (shownStamina.GetValueOrDefault(player.Id) != message)
        {
            shownStamina[player.Id] = message;
            server.Network.Send(player, message);
        }
    }
}
