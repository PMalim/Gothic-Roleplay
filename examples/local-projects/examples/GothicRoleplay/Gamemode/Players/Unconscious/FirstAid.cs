using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Healing an unconscious player: the helper kneels for a moment and gives one healing item.</summary>
public sealed partial class Gamemode
{
    private static readonly AnimationName TreatAnimation = new("T_PLUNDER");

    private sealed record Treatment(Player Helper, Player Patient, string Item, Position Place, TimeSpan EndsAt);

    private readonly Dictionary<PlayerId, Treatment> treatments = [];

    private void StartFirstAid()
    {
        server.Events.Tick.Subscribe(e => UpdateTreatments(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e => treatments.Remove(e.Player.Id));
    }

    private static bool CanReach(Player helper, Player patient) =>
        patient is { IsValid: true, IsSpawned: true, IsDead: true }
        && IsSameWorld(helper.World.Value, patient.World.Value)
        && helper.VirtualWorld.Value == patient.VirtualWorld.Value
        && helper.Position.DistanceTo(patient.Position).Centimeters <= FirstAid.Range;

    /// <summary>Healing items the player has, the weakest first.</summary>
    private IReadOnlyList<(string Item, int Amount, int Health)> RemediesOf(Player helper, Player patient)
    {
        if (!ledgers.TryGetValue(helper.Id, out ItemLedger? ledger))
        {
            return [];
        }

        ItemBook book = director.Content.Items;
        return
        [
            .. ledger.Items
                .Where(item => FirstAid.CanTreat(item, book.Find(item)))
                .Select(item => (Item: item, Amount: ledger.AmountOf(item), Health: FirstAid.HealthAfter(book.Find(item)!, patient.MaxHealth)))
                .OrderBy(remedy => remedy.Health)
                .ThenBy(remedy => remedy.Item, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private void Treat(Player helper, Player patient, string item)
    {
        if (!CanWork(helper, out PlayerSheet? sheet) || sheet.Use is not null || treatments.ContainsKey(helper.Id) || !CanReach(helper, patient))
        {
            return;
        }

        if (helper.WeaponMode != WeaponMode.None)
        {
            Notify(helper, Tr("Put your weapon away first."));
            return;
        }

        if (RemediesOf(helper, patient).All(remedy => !remedy.Item.Equals(item, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        treatments[helper.Id] = new Treatment(helper, patient, item, helper.Position, server.Clock.Elapsed + FirstAid.Duration);
        helper.PlayAnimation(TreatAnimation);
        Notify(patient, Tr("Somebody is trying to bring you round."));
    }

    private void UpdateTreatments(TimeSpan now)
    {
        foreach (Treatment treatment in treatments.Values.ToArray())
        {
            Player helper = treatment.Helper;
            if (!IsStillTreating(treatment))
            {
                treatments.Remove(helper.Id);
                if (helper.IsValid)
                {
                    Notify(helper, Tr("The help was interrupted."));
                }
            }
            else if (now >= treatment.EndsAt)
            {
                treatments.Remove(helper.Id);
                FinishTreatment(treatment);
            }
        }
    }

    private bool IsStillTreating(Treatment treatment) =>
        treatment.Helper.IsValid
        && CanWork(treatment.Helper, out PlayerSheet? sheet)
        && sheet.Use is null
        && treatment.Helper.WeaponMode == WeaponMode.None
        && treatment.Helper.Position.DistanceTo(treatment.Place).Centimeters <= FirstAid.MostMove
        && CanReach(treatment.Helper, treatment.Patient);

    private void FinishTreatment(Treatment treatment)
    {
        (Player helper, Player patient, string item) = (treatment.Helper, treatment.Patient, treatment.Item);
        if (director.Content.Items.Find(item) is not { } definition || !FirstAid.CanTreat(item, definition))
        {
            return;
        }

        using var _ = causes.Begin("use", item);
        if (!ledgers.TryGetValue(helper.Id, out ItemLedger? ledger) || !ledger.TryTake(item, 1))
        {
            Notify(helper, Tr("You no longer have this item."));
            return;
        }

        helper.Inventory.Remove(new ItemInstance(item));
        SaveNow(helper);
        Raise(patient, FirstAid.HealthAfter(definition, patient.MaxHealth));
        Notify(helper, Tr("You brought them round."));
        Notify(patient, Tr("Somebody healed you. You can get up."));
        server.Log($"First aid: {helper.Name} brings {patient.Name} round with {item}.");
    }
}
