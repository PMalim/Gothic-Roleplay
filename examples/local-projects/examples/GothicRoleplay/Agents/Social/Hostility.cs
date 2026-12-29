namespace GothicRoleplay.Agents;

/// <summary>What an NPC does when a player nearby holds a weapon.</summary>
public enum WeaponReaction
{
    /// <summary>Nothing by itself; behaviours may still ask to put the weapon away.</summary>
    None,
    KeepsFighting,
    /// <summary>The whole group attacks at once, without a warning.</summary>
    GroupAttacks,
    AttacksAlone,
}

/// <summary>When a hostile NPC really attacks. Plain logic, without the server.</summary>
public static class Hostility
{
    /// <summary>People wait for a drawn weapon. Animals, and communities set to do so, attack whom they see.</summary>
    public static bool IsEnemyOnSight(Attitude own, bool attacksOnSight) =>
        own == Attitude.Attack || (own == Attitude.Hostile && attacksOnSight);

    /// <param name="group">What the whole group thinks of the player.</param>
    /// <param name="own">What this NPC thinks, with own memories.</param>
    public static WeaponReaction ToDrawnWeapon(Attitude group, Attitude own, bool attacksOnSight)
    {
        if (group == Attitude.Attack)
        {
            return WeaponReaction.KeepsFighting;
        }

        if (attacksOnSight)
        {
            return WeaponReaction.None;
        }

        if (group == Attitude.Hostile)
        {
            return WeaponReaction.GroupAttacks;
        }

        return own == Attitude.Hostile ? WeaponReaction.AttacksAlone : WeaponReaction.None;
    }
}
