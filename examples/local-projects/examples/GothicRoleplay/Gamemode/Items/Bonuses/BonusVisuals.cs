using GothicOnline.Api;
using GothicRoleplay.Items;

namespace GothicRoleplay;

/// <summary>What bonuses look like: animation overlays, effects and the list on the player's screen.</summary>
public sealed partial class Gamemode
{
    private static void ApplyOverlays(Player player, PlayerSheet sheet)
    {
        IReadOnlySet<string> wanted = sheet.Bonuses.Overlays;
        foreach (string overlay in sheet.Overlays.Except(wanted, StringComparer.OrdinalIgnoreCase).ToArray())
        {
            player.RemoveOverlay(new MdsName(overlay));
            sheet.Overlays.Remove(overlay);
        }

        foreach (string overlay in wanted)
        {
            if (sheet.Overlays.Add(overlay))
            {
                player.ApplyOverlay(new MdsName(overlay));
            }
        }
    }

    private void ApplyVisuals(Player player, PlayerSheet sheet)
    {
        IReadOnlySet<string> wanted = sheet.Bonuses.Visuals;
        foreach (string visual in sheet.Visuals.Except(wanted, StringComparer.OrdinalIgnoreCase).ToArray())
        {
            sheet.Visuals.Remove(visual);
            SendToAll(new VisualMessage(player.Id.Value, visual, 0));
        }

        foreach (string visual in wanted)
        {
            if (sheet.Visuals.Add(visual))
            {
                SendToAll(new VisualMessage(player.Id.Value, visual, VisualMessage.UntilRemoved));
            }
        }
    }

    /// <summary>Lasting effects of other players for somebody who has just joined.</summary>
    private void SendVisualsTo(Player viewer)
    {
        foreach ((PlayerId id, PlayerSheet sheet) in sheets)
        {
            foreach (string visual in sheet.Visuals)
            {
                server.Network.Send(viewer, new VisualMessage(id.Value, visual, VisualMessage.UntilRemoved));
            }
        }
    }

    private void SendToAll(VisualMessage message)
    {
        foreach (Player viewer in server.Players)
        {
            server.Network.Send(viewer, message);
        }
    }

    private void SendBonuses(Player player, PlayerSheet sheet)
    {
        TimeSpan now = server.Clock.Elapsed;
        IReadOnlyList<ActiveBonus> active = sheet.Bonuses.Active;
        server.Network.Send(player, new BonusesMessage(
            [.. active.Select(bonus => bonus.Item)],
            [.. active.Select(bonus => bonus.Definition.ShownIcon.ToString())],
            [.. active.Select(bonus => bonus.Definition.Name)],
            [.. active.Select(bonus => string.Join('\n', bonus.Definition.Parts(bonus.Stacks)))],
            [.. active.Select(bonus => (int)(bonus.EndsAt - now).TotalMilliseconds)],
            [.. active.Select(bonus => (byte)bonus.Stacks)],
            [.. active.Select(bonus => bonus.Definition.Harmful)]));
    }

    /// <summary>
    /// Before the gamemode stops: the player stays on the server without extras and the new version counts them anew.
    /// </summary>
    private void StopBonuses()
    {
        foreach (Player player in server.Players)
        {
            if (!sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
            {
                continue;
            }

            InterruptUse(player, sheet);
            sheet.Bonuses.Lasting = [];
            sheet.Bonuses.Clear();
            BonusesChanged(player, sheet);
            foreach (PlayerAttribute attribute in PlayerAttributes.All)
            {
                WriteAttribute(player, attribute, sheet.Basis[attribute]);
            }
        }
    }
}
