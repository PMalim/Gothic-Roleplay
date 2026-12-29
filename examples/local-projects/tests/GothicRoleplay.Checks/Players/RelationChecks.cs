using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.BehaviorTree;
using GothicRoleplay.Characters;
using GothicRoleplay.Definitions;
using GothicRoleplay.Dialogues;
using GothicRoleplay.Editor;
using GothicRoleplay.Generation;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Nav;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;
using GothicRoleplay.Prologue;
using GothicRoleplay.Relations;
using GothicRoleplay.Trading;
using GothicRoleplay.WorldData;
using GothicRoleplay;
using System.Text.Json.Nodes;
using System.Text.Json;

/// <summary>Affinity, reputation and grudges.</summary>
internal static class RelationChecks
{
    public static void Run(CheckThat Check)
    {
        Deeds(Check);
    }

    private static void Deeds(CheckThat Check)
    {
        var settings = new Settings
        {
            Factions = new(StringComparer.OrdinalIgnoreCase)
            {
                ["FAC_LOBART"] = new() { ["wolves"] = Relation.Hostile },
                ["FAC_GUARDS"] = new(),
                ["wolves"] = new(),
            },
            Communities = new(StringComparer.OrdinalIgnoreCase)
            {
                ["FAC_LOBART"] = new() { Factions = ["FAC_LOBART"], Allies = new() { ["city"] = 0.25 } },
                ["city"] = new() { Factions = ["FAC_GUARDS"] },
            },
        };
        RelationRules rules = settings.Relations;
        var vino = new NpcIdentity("raker:vino", "Vino", "Parobek", "FAC_LOBART", "FAC_LOBART");
        var wolf = new NpcIdentity("wolf:wolf", "Wilk", "Wilk", "", "wolves");
        DateTimeOffset noon = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        var relations = new PlayerRelations();

        relations.Talk(vino, settings, noon);
        relations.Talk(vino, settings, noon.AddMinutes(1));
        Check("Relations: talk counts once", relations.AffinityOf(vino.Key) == rules.Talk && relations.Npcs.Single().Talks == 1);
        Check("Relations: community hears", relations.ReputationIn("FAC_LOBART") == 1);
        for (int i = 1; i < 60; i++) relations.Talk(vino, settings, noon.AddHours(i));
        Check("Relations: talking has a limit", relations.AffinityOf(vino.Key) == rules.TalkLimit);

        relations = new PlayerRelations();
        relations.Hit(vino, settings);
        Check("Relations: hit", relations.AffinityOf(vino.Key) == -8 && relations.ReputationIn("FAC_LOBART") == -4 && relations.ReputationIn("city") == -1);
        relations.Kill(vino, settings);
        Check("Relations: kill", relations.AffinityOf(vino.Key) == -68 && relations.ReputationIn("FAC_LOBART") == -34);
        relations.Kill(vino, settings);
        Check("Relations: clamped", relations.AffinityOf(vino.Key) == -100 && relations.Npcs.Single().Kills == 2);
        int before = relations.ReputationIn("FAC_LOBART");
        relations.Kill(wolf, settings);
        Check("Relations: enemy of the farm", relations.ReputationIn("FAC_LOBART") == before + rules.EnemyKill && relations.Npcs.Count == 1);
        relations.Recover(1, rules);
        Check("Relations: slow recovery", relations.AffinityOf(vino.Key) == -100);
        relations.Recover(1, rules);
        Check("Relations: recovery adds up", relations.AffinityOf(vino.Key) == -99);
        relations.Recover(24000, rules);
        Check("Relations: recovery stops at zero", relations.AffinityOf(vino.Key) == 0 && relations.ReputationIn("FAC_LOBART") == 0);
        relations.Hit(vino, settings);
        relations.Forgive();
        Check("Relations: forgiven", relations.AffinityOf(vino.Key) == 0 && relations.ReputationIn("FAC_LOBART") == 0);

        foreach (Attitude attitude in new[] { Attitude.Friend, Attitude.Neutral, Attitude.Cold, Attitude.Hostile })
            Check("Relations: guild alone decides without deeds: " + attitude, rules.AttitudeFor(rules.PointsOf(attitude)) == attitude);

        var memory = new SocialMemory();
        memory.Offend("FAC_LOBART", "Jan", TimeSpan.Zero, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(50));
        TimeSpan left = memory.GrudgesOf("jan", TimeSpan.FromSeconds(20)).Single().Left;
        var restarted = new SocialMemory();
        restarted.RestoreGrudge("FAC_LOBART", "Jan", TimeSpan.FromSeconds(2) + left);
        Check("Relations: grudge survives a restart", restarted.Of("FAC_LOBART", "Jan", TimeSpan.FromSeconds(31), Attitude.Neutral) == Attitude.Hostile
            && restarted.Of("FAC_LOBART", "Jan", TimeSpan.FromSeconds(33), Attitude.Neutral) == Attitude.Neutral);
    }
}
