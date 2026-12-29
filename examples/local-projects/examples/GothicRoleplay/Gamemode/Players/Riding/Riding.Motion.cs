using GothicOnline.Api;
using GothicOnline.Commands;
using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Gaits, jumps and keeping the rider on the horse.</summary>
public sealed partial class Gamemode
{
    private void RideMotion(Ride ride, byte motion)
    {
        ride.Motion = motion;
        ride.Serial = ++rideSerial;
        ride.Unlock = server.Clock.Elapsed + RideRules.Duration(motion);
        PublishRide(ride);
    }

    private void PublishRide(Ride ride)
    {
        var packet = new RideStateMessage(ride.Rider.Id.Value, ride.Horse.Id.Value, ride.Motion, ride.Serial, ride.Side);
        foreach (Player other in server.Players)
            if (other.IsValid && other.IsSpawned) server.Network.Send(other, packet);
        ride.Sync = server.Clock.Elapsed + TimeSpan.FromSeconds(1);
    }

    private void UpdateRides(TimeSpan now)
    {
        if (now < rideTick || rides.Count == 0) return;
        rideTick = now + TimeSpan.FromMilliseconds(70);
        foreach (var ride in rides.Values.ToArray())
        {
            Player p=ride.Rider;
            Npc horse=ride.Horse;
            try
            {
                if (!p.IsValid || !p.IsSpawned || p.IsDead || !director.IsPlaying(p) || p.Instance != NpcInstance.Hero ||
                    !horse.IsValid || horse.IsDead || !ride.Agent.IsAlive || ride.Agent.Npc!=horse ||
                    horse.VirtualWorld!=p.VirtualWorld || !IsSameWorld(p.World.Value,horse.World.Value))
                {
                    Release(ride,false);
                    continue;
                }
                var at=p.Position;
                var target=new Position(at.X,at.Y+RideRules.Height,at.Z);
                if (target.DistanceTo(horse.Position).Centimeters>650)
                {
                    Release(ride,false);
                    continue;
                }
                // Follow the ordinary, replicated player. Never accept coordinates from RideInput.
                // Every client keeps the horse under its rider by itself. A correction from here arrives late and would
                // throw a running horse back for a moment, so it waits until they stand.
                TimeSpan rested = ride.RestedFor(at, p.Angle, now);
                if (RideRules.NeedsCorrection(target.DistanceTo(horse.Position).Centimeters, rested))
                {
                    horse.Position = target;
                }

                if (rested >= RideRules.Rest)
                {
                    horse.SetAngle(p.Angle, false);
                }

                ride.Agent.Position=target;
                UpdateSide(ride, at);
                if (ride.Motion>=5 && now>=ride.Unlock)
                {
                    if (ride.Motion==9) Release(ride,true);
                    else
                    {
                        if (ride.Motion == 8)
                        {
                            p.ApplyOverlay(SaddleBowOverlay);
                        }

                        RideMotion(ride, ride.Motion == RideRules.Jump ? ride.Gait : (byte)1);
                    }
                }
                else if (now>=ride.Sync) PublishRide(ride);
            }
            catch (Exception ex) when (ex is GothicApiException or ObjectDisposedException)
            {
                server.Log("Riding: "+ex.Message);
                Release(ride,false);
            }
        }
    }

    /// <summary>At a run the rider cuts towards the target, and without one to the side they turn to.</summary>
    private void UpdateSide(Ride ride, Position at)
    {
        Player rider = ride.Rider;
        double turned = ride.TurnedTo(rider.Angle.Degrees);
        if (rider.WeaponMode is not (WeaponMode.OneHandedSword or WeaponMode.TwoHandedSword or WeaponMode.Dagger))
        {
            return;
        }

        Position? enemy = rider.Focus is { IsValid: true } focus && focus != ride.Horse ? focus.Position : null;
        byte side = RideRules.SideOf(at, rider.Facing, enemy, turned, ride.Side);
        if (side != ride.Side)
        {
            ride.Side = side;
            PublishRide(ride);
        }
    }

    private void Release(Ride ride,bool beside)
    {
        if (!rides.Remove(ride.Rider.Id)) return;
        ride.Agent.Mounted=false;
        ride.Agent.Wake=true;
        Player p=ride.Rider;
        void Clean(Action action)
        {
            try { action(); }
            catch (Exception e) when (e is GothicApiException or ObjectDisposedException)
            { server.Log("End of the ride: "+e.Message); }
        }
        if (p.IsValid)
        {
            Clean(()=>p.RemoveOverlay(SaddleBowOverlay));
            Clean(()=>p.RemoveOverlay(SaddleOverlay));
            if (beside && p.IsSpawned && !p.IsDead)
                Clean(()=>p.Position=RideRules.Beside(p.Position,p.Facing));
        }
        if (ride.Horse.IsValid) Clean(()=>ride.Horse.Collision=ride.Collision);
        Clean(()=>RideMotion(ride,0));
    }
}
