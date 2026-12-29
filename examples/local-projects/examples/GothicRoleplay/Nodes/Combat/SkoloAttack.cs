namespace GothicRoleplay.Nodes;

internal enum SkoloMove { Approach, Bite, Double, Slash, Maul, Pounce }

/// <summary>Distances in cm, contact frames in LAB_SKOLO at 25 fps.</summary>
internal static class SkoloCombat
{
    internal static SkoloMove Choose(float distance, int roll)
    {
        if (distance <= 125)
            return roll < 50 ? SkoloMove.Bite : roll < 85 ? SkoloMove.Double : SkoloMove.Slash;
        if (distance <= 180)
            return roll < 20 ? SkoloMove.Bite : roll < 50 ? SkoloMove.Double : roll < 85 ? SkoloMove.Slash : SkoloMove.Maul;
        if (distance <= 215)
            return roll < 55 ? SkoloMove.Slash : SkoloMove.Maul;
        if (distance <= 223) return SkoloMove.Maul;
        if (distance is >= 270 and <= 395 && roll < (distance < 330 ? 45 : 80)) return SkoloMove.Pounce;
        return SkoloMove.Approach;
    }

    // Forward and Run have native damage events. Only the three extra clips need hitPlayer.
    internal static SkoloClip? Clip(SkoloMove move) => move switch
    {
        SkoloMove.Bite => new("T_LAB_BITE", 20, 217, 46, 8),
        SkoloMove.Double => new("T_LAB_DOUBLE", 32, 213, 53, 9, 19),
        SkoloMove.Maul => new("T_LAB_MAUL", 36, 223, 38, 17),
        _ => null
    };
}

internal readonly record struct SkoloClip(string Animation, int End, float Reach, float HalfArc, int First, int? Second = null)
{
    internal TimeSpan At(int frame) => TimeSpan.FromMilliseconds(frame * 40);
    internal bool InArc(float distance, float degrees) => distance <= Reach && degrees <= HalfArc;
    internal int? Next(int count) => count switch { 0 => First, 1 => Second, _ => null };
}

/// <summary>One committed attack. Approach returns failure so the selector closes the gap instead.</summary>
internal sealed class SkoloAttack(TargetRef target) : Attack(target, TimeSpan.FromSeconds(3), MeleeAttack.Forward)
{
    private SkoloMove? move;
    private SkoloClip? clip;
    private TimeSpan started;
    private int contacts;
    private Player? host;

    protected override void OnEnter(BtContext context)
    {
        base.OnEnter(context);
        move = null;
        clip = null;
        contacts = 0;
        host = null;
    }

    protected override NodeStatus Execute(BtContext context)
    {
        NpcAgent agent = Agent(context);
        if (!agent.IsAlive || agent.Spec.Instance.Value != "LAB_SKOLO") return NodeStatus.Failure;
        // hitPlayer needs a real player. Keep ordinary G2O attacks and offline simulation for NPC opponents.
        if (Victim is not Player player)
        {
            if (move is null && (agent.Director.PositionOf(Victim) is not { } at ||
                at.DistanceTo(agent.Position).Centimeters > 215)) return NodeStatus.Failure;
            move = SkoloMove.Slash;
            return base.Execute(context);
        }

        if (move is not null && clip is null) return base.Execute(context);
        Npc npc = agent.Npc!;
        if (!agent.Hosted || !player.IsValid || !agent.Director.IsPlaying(player) ||
            agent.Director.Ghosts.Contains(player.Id) || agent.Director.Editing.Contains(player.Id) ||
            !agent.Director.IsAlive(player)) return NodeStatus.Failure;

        if (move is null)
        {
            Position at = player.Position;
            float distance = npc.Position.DistanceTo(at).Centimeters;
            move = SkoloCombat.Choose(distance, agent.Random.Next(100));
            if (move == SkoloMove.Approach) return NodeStatus.Failure;
            Note = move.Value.ToString();
            clip = SkoloCombat.Clip(move.Value);
            if (clip is null) return base.Execute(context);
            started = context.Now;
            host = agent.Host;
            agent.Director.Commands.Prepare(agent);
            agent.Director.Commands.Face(agent, at);
            agent.Director.Commands.Animate(agent, clip.Value.Animation);
        }

        if (agent.Host != host || agent.CurrentAction is not null) return NodeStatus.Failure;
        if (clip is not { } strike) return NodeStatus.Failure;
        TimeSpan elapsed = context.Now - started;
        if (elapsed >= strike.At(strike.End)) return NodeStatus.Success;
        if (strike.Next(contacts) is int frame && elapsed >= strike.At(frame))
        {
            // Consume a miss as well. Never replay a late hit or combine both bites after a server stall.
            contacts++;
            if (elapsed - strike.At(frame) <= TimeSpan.FromMilliseconds(160) &&
                !npc.IsDead && npc.Host == host && player.IsSpawned && !player.IsDead &&
                npc.World == player.World && npc.VirtualWorld == player.VirtualWorld)
            {
                Position from = npc.Position, to = player.Position;
                float angle = agent.Director.Commands.AngleTo(agent, to) ?? 0;
                if (strike.InArc(from.DistanceTo(to).Centimeters, angle) && agent.Director.Nav.Clear(from, to) != false)
                    npc.Hit(player);
            }
        }

        // Wake at the contact even when normal AI thinks only every 300 ms.
        TimeSpan next = started + strike.At(strike.Next(contacts) ?? strike.End);
        if (agent.NextThink > next) agent.NextThink = next;
        return NodeStatus.Running;
    }

    protected override int Start(NpcAgent agent, BtContext context) =>
        move == SkoloMove.Pounce && Victim is Player player
            ? agent.Director.Commands.AttackMelee(agent, player, MeleeAttack.Run)
            : base.Start(agent, context);
}
