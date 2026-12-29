using GothicOnline.Commands;
using GothicRoleplay.Persistence;

namespace GothicRoleplay;

/// <summary>
/// Permanent death of NPCs: the save in the database and the command /revive. The revenge of the group is counted by
/// AgentDirector.
/// </summary>
public sealed partial class Gamemode
{
    private bool gravesLoaded;
    private bool gravesLoading;

    private void StartGraves()
    {
        director.Murdered += (agent, player) =>
        {
            NpcIdentity identity = director.IdentityOf(agent);
            string label = director.Content.Settings.Communities[identity.Community].Label;
            player.SendMessage(Texts.Error, Tr($"{agent.Name} is dead. {label} will not forget you this."));
            store?.SaveDeath(new NpcDeath(agent.Key, agent.Name, identity.Community, identityKeys.GetValueOrDefault(player.Id, "")));

            if (TryCharacter(player, out var character))
            {
                SavePlayer(player, character);
            }
        };
    }

    private async Task LoadGraves()
    {
        if (gravesLoaded || gravesLoading)
        {
            return;
        }

        gravesLoading = true;
        try
        {
            IReadOnlyList<string> keys = await store!.LoadDeaths();
            await LoadSoils();
            await LoadLife();
            director.Bury(keys);
            gravesLoaded = true;
            if (keys.Count > 0)
            {
                server.Log($"Database: {keys.Count} characters killed for good.");
            }
        }
        finally
        {
            gravesLoading = false;
        }
    }

    /// <summary>When the database started later than the server.</summary>
    private void RetryGraves()
    {
        if (store is null || gravesLoaded || gravesLoading)
        {
            return;
        }

        server.Run(async () =>
        {
            try
            {
                await LoadGraves();
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                server.Log($"Database: the deaths of NPCs were not loaded: {error.Message}");
            }
        });
    }

    [Command("revive", Permission = Accounts.AdminList.Permission, Description = "brings back those killed for good: /revive <name or group id>, /revive * (everybody)")]
    private string Revive(Player caller, string who)
    {
        IReadOnlyList<string> back = director.Revive(agent => who == "*"
            || agent.Name.Contains(who, StringComparison.OrdinalIgnoreCase)
            || director.IdentityOf(agent).Community.Equals(who, StringComparison.OrdinalIgnoreCase));

        if (back.Count == 0)
        {
            return Tr($"There is nobody like that among the {director.Fallen.Count} killed for good.");
        }

        store?.DeleteDeaths(back);
        return Tr($"Back to life: {back.Count}. The revenge of the group goes on, /forgive ends it.");
    }
}
