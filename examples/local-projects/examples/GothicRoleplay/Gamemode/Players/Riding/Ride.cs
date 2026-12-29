using GothicOnline.Api;
using GothicOnline.Commands;
using GothicOnline.Network;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>A rider and the horse under them.</summary>
    private sealed class Ride(Player player, NpcAgent agent, Npc horse)
    {
        public Player Rider { get; } = player;
        public NpcAgent Agent { get; } = agent;
        public Npc Horse { get; } = horse;
        public bool Collision { get; } = horse.Collision;
        public byte Motion;
        public int Serial;
        public TimeSpan Unlock, Sync;

        /// <summary>The gait before a jump: the horse returns to it after landing.</summary>
        public byte Gait = 1;

        /// <summary>The side of a strike at a run.</summary>
        public byte Side = RideRules.RightSide;

        private double lastDegrees;

        public double TurnedTo(double degrees)
        {
            double turned = Math.IEEERemainder(degrees - lastDegrees, 360);
            lastDegrees = degrees;
            return turned;
        }

        private Position lastPlace;
        private Angle lastAngle;
        private TimeSpan restingSince;

        /// <summary>How long the rider has been standing without turning.</summary>
        public TimeSpan RestedFor(Position place, Angle angle, TimeSpan now)
        {
            if (place.DistanceTo(lastPlace).Centimeters > 3 || !angle.Equals(lastAngle))
            {
                restingSince = now;
            }

            lastPlace = place;
            lastAngle = angle;
            return now - restingSince;
        }
    }
}
