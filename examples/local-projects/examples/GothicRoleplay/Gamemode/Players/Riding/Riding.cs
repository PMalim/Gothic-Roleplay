using GothicOnline.Api;
using GothicOnline.Commands;
using GothicOnline.Network;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private static readonly MdsName SaddleOverlay = new("HUMANS_RIDE_V3.MDS");
    private static readonly MdsName SaddleBowOverlay = new("HUMANS_RIDE_BOW.MDS");
    private readonly Dictionary<PlayerId, Ride> rides = [];
    private int rideSerial;
    private TimeSpan rideTick;

    private void StartRiding()
    {
        server.Network.Register<RideStateMessage>();
        server.Network.On<RideInputMessage>((player, input) =>
        {
            if (!rides.TryGetValue(player.Id, out var ride)) return;
            if (input.Motion == 0) { Dismount(ride); return; }
            if (!RideRules.CanChange(input.Motion, ride.Motion, server.Clock.Elapsed, ride.Unlock)) return;
            // With the bow out the game itself steers the rider.
            if (input.Motion > 1 && player.WeaponMode != WeaponMode.None) return;
            if (input.Motion == RideRules.Jump)
            {
                ride.Gait = ride.Motion;
            }

            RideMotion(ride, input.Motion);
        }, new PacketLimits(maximumBytes: 16, messagesPerSecond: 16));
        server.Events.Tick.Subscribe(e => UpdateRides(e.Elapsed));
        server.Events.PlayerDisconnected.Subscribe(e =>
        {
            if (rides.TryGetValue(e.Player.Id, out var ride)) Release(ride, false);
        }, priority: 150);
        server.Events.CharacterDied.Subscribe(e =>
        {
            foreach (var ride in rides.Values.ToArray())
                if (e.Victim == ride.Horse || e.Victim == ride.Rider) Release(ride, false);
        });
    }

    private void StopRiding()
    {
        foreach (var ride in rides.Values.ToArray()) Release(ride, false);
    }

    [Command("dismount", Description = "gets off the horse (also left Ctrl)")]
    private string LeaveSaddle(Player player)
    {
        if (!rides.TryGetValue(player.Id, out var ride)) return Tr("You are not on a horse.");
        Dismount(ride);
        return "";
    }

    private void Dismount(Ride ride)
    {
        if (ride.Motion == 9) return;
        if (server.Clock.Elapsed < ride.Unlock)
        {
            ride.Rider.SendMessage(Texts.Info,Tr("Wait until the move ends."));
            return;
        }
        if (ride.Rider.WeaponMode != WeaponMode.None)
        {
            ride.Rider.SendMessage(Texts.Info, Tr("Put your weapon away first."));
            return;
        }
        ride.Rider.RemoveOverlay(SaddleBowOverlay); // getting off is a standing animation
        RideMotion(ride, 9);
    }

    private void Mount(Player player, NpcAgent agent)
    {
        if (agent.Npc is not { IsValid: true, IsDead: false } horse ||
            player.Focus != horse || player.Instance != NpcInstance.Hero ||
            player.WeaponMode != WeaponMode.None || horse.VirtualWorld != player.VirtualWorld ||
            !IsSameWorld(player.World.Value, horse.World.Value) ||
            sheets.GetValueOrDefault(player.Id)?.Use is not null) return;
        if (!RideRules.Near(player.Position,horse.Position))
        {
            player.SendMessage(Texts.Info,Tr("Come closer to the saddle."));
            return;
        }
        if (IsSomebodyElses(agent, player))
        {
            player.SendMessage(Texts.Info, Tr("This horse belongs to somebody else."));
            return;
        }
        if (!RideRules.Available(agent.Mounted, rides.ContainsKey(player.Id)))
        {
            player.SendMessage(Texts.Info,Tr("This horse already has a rider."));
            return;
        }
        var ride = new Ride(player,agent,horse);
        if (!player.ApplyOverlay(SaddleOverlay))
        {
            player.SendMessage(Texts.Error,Tr("The riding animations could not be loaded."));
            return;
        }
        rides.Add(player.Id,ride);
        try
        {
            agent.Mounted = true;
            horse.Actions.Clear();
            agent.ResetActions();
            horse.Collision = false;
            player.SetAngle(horse.Angle,false);
            var saddle = horse.Position;
            player.Position = new Position(saddle.X, saddle.Y - RideRules.Height, saddle.Z);
            RideMotion(ride,8);
            player.SendMessage(Texts.Title,Tr("W: walk, Shift: canter, Alt: gallop. A/D: turn. Space: jump. Q/E: sidestep. S: step back. Left Ctrl: get off."));
            player.SendMessage(Texts.Info, Tr("1: melee weapon, 2: bow. You fight as on foot; with a sword hold the attack to cut right and left in turn."));
        }
        catch
        {
            Release(ride,true);
            throw;
        }
    }
}
