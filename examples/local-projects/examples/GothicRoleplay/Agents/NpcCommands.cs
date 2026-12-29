namespace GothicRoleplay.Agents;

/// <summary>
/// Orders for NPCs. Movement is our own G2O actions from <c>server/gothic-roleplay/server/npc-actions</c> (the
/// hosting client runs them every frame: steering, running, the route over waypoints, a hop when blocked); strikes and shots
/// are actions of G2O. Every order returns the id of the action whose result (onNpcActionFinished) the leaf of the tree
/// waits for; −1: impossible.
/// </summary>
public sealed class NpcCommands(Server server)
{
    public const int Walk = 1, Route = 2, Hop = 4;

    /// <summary>
    /// Before a new action: clears the queue of the NPC (one action at a time), puts the tool away, leaves the furniture
    /// and, when the character sits, sleeps or stands guard, plays the animation leaving that pose, so it does not move off
    /// sitting.
    /// </summary>
    public void Prepare(NpcAgent agent)
    {
        Npc npc = agent.Npc!;
        if (agent.CurrentAction is not null || agent.QueuedActions > 0) npc.Actions.Clear();
        agent.CurrentAction = null;
        if (agent.Tool is { } tool)
        {
            agent.Tool = null;
            try { npc.Inventory.UseToState(tool, -1); } catch (Exception e) when (e is ArgumentException or GothicApiException) { }
        }
        if (agent.Mob is { } mob)
        {
            agent.Mob = null;
            try { npc.UseClosestMob(mob, -1); } catch (Exception e) when (e is ArgumentException or GothicApiException) { }
        }
        if (agent.Posture is { } exit)
        {
            agent.Posture = null;
            try { npc.PlayAnimation(new AnimationName(exit)); } catch (Exception e) when (e is ArgumentException or GothicApiException) { }
        }
    }

    public int Goto(NpcAgent agent, Position goal, float stop, bool walk, bool route, TimeSpan timeout) =>
        Script("npcbGoto", agent.Npc!.Id.Value, goal.X, goal.Y, goal.Z, stop, (walk ? Walk : 0) | (route ? Route : 0) | (agent.MayHop ? Hop : 0), WalkMilliseconds(timeout));

    /// <summary>
    /// A walk along a ready route from the walk grid. A hop over an obstacle comes only after several tries and never in a
    /// fight (<see cref="NpcAgent.MayHop"/>).
    /// </summary>
    public int Follow(NpcAgent agent, Nav.NavRoute route, float stop, bool walk, TimeSpan timeout) =>
        Script("npcbFollow", agent.Npc!.Id.Value, stop, (walk ? Walk : 0) | (agent.MayHop ? Hop : 0), WalkMilliseconds(timeout),
            string.Join(',', route.Points.Select(p => FormattableString.Invariant($"{p.At.X:0},{p.At.Y:0},{p.At.Z:0},{CornerReach(p.Clearance)}"))));

    // How early the client starts to turn (cm): by a wall almost at the bend, in an open field in a wide arc.
    private static int CornerReach(byte clearance) => clearance switch { <= 1 => 60, 2 => 100, _ => 180 };

    public int Chase(NpcAgent agent, Character target, float stop, bool walk, TimeSpan timeout) =>
        Script("npcbChase", agent.Npc!.Id.Value, IdOf(target), stop, walk ? Walk : 0, Milliseconds(timeout));

    public int Flee(NpcAgent agent, Position threat, float safe, TimeSpan timeout) =>
        Script("npcbFlee", agent.Npc!.Id.Value, threat.X, threat.Y, threat.Z, safe, Milliseconds(timeout));

    public int Animate(NpcAgent agent, string animation)
    {
        agent.Npc!.PlayAnimation(new AnimationName(animation));
        return agent.Npc.Actions.LastId.Value;
    }

    /// <summary>Circles in front of the opponent and avoids their strikes (guard.nut).</summary>
    /// <param name="reaction">Chance in % to react to a swing in time.</param>
    public int Guard(NpcAgent agent, Character enemy, float distance, TimeSpan time, int reaction) =>
        Script("npcbGuard", agent.Npc!.Id.Value, IdOf(enemy), distance, Milliseconds(time), Math.Clamp(reaction, 0, 100));

    public int AttackMelee(NpcAgent agent, Character target, MeleeAttack attack)
    {
        agent.Npc!.AttackMelee(target, attack, combo: 1, turn: true);
        return agent.Npc.Actions.LastId.Value;
    }

    public int AttackRanged(NpcAgent agent, Character target)
    {
        agent.Npc!.AttackRanged(target, turn: true);
        return agent.Npc.Actions.LastId.Value;
    }

    public int DrawWeapon(NpcAgent agent, WeaponMode mode)
    {
        agent.Npc!.DrawWeapon(mode);
        return agent.Npc.Actions.LastId.Value;
    }

    public int UseMob(NpcAgent agent, string scheme, int state)
    {
        agent.Npc!.UseClosestMob(scheme, state);
        return agent.Npc.Actions.LastId.Value;
    }

    /// <summary>Takes an item in hand and uses it in a loop (e.g. ITMI_RAKE state 1 rakes); the NPC has to own it.</summary>
    public void UseItem(NpcAgent agent, ItemInstance item, int state) => agent.Npc!.Inventory.UseToState(item, state);

    /// <summary>A turn without the action queue (a state G2O synchronises).</summary>
    public void Face(NpcAgent agent, Position target)
    {
        Position from = agent.Position;
        if (Math.Abs(target.X - from.X) + Math.Abs(target.Z - from.Z) < 1) return;
        // G2O's own angle convention (getVectorAngle), the same the client uses for setPlayerAngle.
        agent.Npc!.SetAngle(new Angle(server.Scripting.Call<float>("getVectorAngle", from.X, from.Z, target.X, target.Z)));
    }

    /// <summary>A turning step: played by the host, with the animation of stepping in place.</summary>
    public int Turn(NpcAgent agent, Position target) => Script("npcbTurn", agent.Npc!.Id.Value, target.X, target.Z);

    /// <summary>How many degrees it has to turn to face the target; null: it stands exactly in it.</summary>
    public float? AngleTo(NpcAgent agent, Position target)
    {
        Position from = agent.Position;
        if (Math.Abs(target.X - from.X) + Math.Abs(target.Z - from.Z) < 1) return null;
        float wanted = server.Scripting.Call<float>("getVectorAngle", from.X, from.Z, target.X, target.Z);
        return Math.Abs(MathF.IEEERemainder(wanted - agent.Npc!.Angle.Degrees, 360));
    }

    private int Script(string function, params object?[] arguments) =>
        server.Scripting.Call(function, arguments) is long id ? (int)id : -1;

    private static int Milliseconds(TimeSpan timeout) => (int)Math.Clamp(timeout.TotalMilliseconds, 200, 60000);

    // A walk across the whole city takes minutes.
    private static int WalkMilliseconds(TimeSpan timeout) => (int)Math.Clamp(timeout.TotalMilliseconds, 200, 600000);

    public static int IdOf(Character character) => character switch
    {
        Player player => player.Id.Value,
        Npc npc => npc.Id.Value,
        _ => throw new ArgumentException("Unknown kind of character.", nameof(character)),
    };
}
