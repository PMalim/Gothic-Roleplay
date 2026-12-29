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

/// <summary>Who is angry with whom, and for how long.</summary>
internal static class SocialMemoryChecks
{
    public static void Run(BehaviorContent content, CheckThat Check)
    {
        foreach (GuildDef guild in content.Settings.Guilds.Values) Check("guild knows the farm: " + guild.Label, guild.Attitudes.ContainsKey("FAC_LOBART") && guild.Label.Length > 0);

        static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
        var social = new SocialMemory();
        Check("social: guild first", social.Of("FAC_LOBART", "Jan", S(0), Attitude.Friend) == Attitude.Friend);
        Check("social: keep starts nothing", Keep(social, 0) == Attitude.Neutral);
        Check("social: new fight", social.Offend("FAC_LOBART", "Jan", S(0), S(25), S(1000)) && !social.Offend("fac_lobart", "jan", S(5), S(25), S(1000)));
        Check("social: everybody attacks, whatever the guild", social.Of("FAC_LOBART", "Jan", S(29), Attitude.Friend) == Attitude.Attack);
        Check("social: others are not blamed", social.Of("FAC_LOBART", "Ola", S(10), Attitude.Neutral) == Attitude.Neutral && social.Of("FAC_GUARDS", "Jan", S(10), Attitude.Neutral) == Attitude.Neutral);
        Check("social: grudge after the fight", social.Of("FAC_LOBART", "Jan", S(31), Attitude.Friend) == Attitude.Hostile);
        Check("social: provoked again, grudge not longer", social.Offend("FAC_LOBART", "Jan", S(100), S(25), TimeSpan.Zero) && social.Of("FAC_LOBART", "Jan", S(1006), Attitude.Neutral) == Attitude.Neutral);
        social.Offend("FAC_LOBART", "Jan", S(2000), S(25), S(1000));
        Check("social: drawn weapon keeps the fight", Keep(social, 2020) == Attitude.Attack && social.Of("FAC_LOBART", "Jan", S(2040), Attitude.Neutral) == Attitude.Attack);
        social.StopFighting("JAN", S(2041));
        Check("social: beaten player, grudge stays", social.Of("FAC_LOBART", "Jan", S(2041), Attitude.Neutral) == Attitude.Hostile);
        social.Forgive("Jan");
        Check("social: forgiven", social.Of("FAC_LOBART", "Jan", S(2042), Attitude.Cold) == Attitude.Cold);

        static Attitude Keep(SocialMemory memory, double at)
        {
            memory.KeepFighting("FAC_LOBART", "Jan", S(at), S(25));
            return memory.Of("FAC_LOBART", "Jan", S(at), Attitude.Neutral);
        }
    }
}
