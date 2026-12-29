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

/// <summary>Keys of players and what they were given.</summary>
internal static class IdentityChecks
{
    public static void Run(CheckThat Check)
    {
        Identities(Check);
        Ledger(Check);
    }

    private static void Identities(CheckThat Check)
    {
        var identity = new PlayerIdentity(new byte[32]);
        string key = identity.KeyFor("account", "Diego");
        Check("Identity: stable", key == new PlayerIdentity(new byte[32]).KeyFor("account", " diego "));
        Check("Identity: short hex", key.Length == 16 && key.All(char.IsAsciiHexDigitLower));
        Check("Identity: other nickname", key != identity.KeyFor("account", "Gorn"));
        Check("Identity: other account", key != identity.KeyFor("other", "Diego"));
        Check("Identity: other server", key != new PlayerIdentity([.. Enumerable.Repeat((byte)1, 32)]).KeyFor("account", "Diego"));

        string folder = Path.Combine(Path.GetTempPath(), "gothic-roleplay-" + Guid.NewGuid().ToString("N"));
        string file = Path.Combine(folder, "identity.key");
        string first = PlayerIdentity.Load(file).KeyFor("account", "Diego");
        Check("Identity: survives a restart", first == PlayerIdentity.Load(file).KeyFor("account", "Diego"));
        Directory.Delete(folder, true);
    }

    private static void Ledger(CheckThat Check)
    {
        var ledger = new ItemLedger();
        ledger.Add("ITFO_APPLE", 6);
        Check("Ledger: takes part", ledger.TryTake("itfo_apple", 4));
        Check("Ledger: refuses more than granted", !ledger.TryTake("ITFO_APPLE", 3));
        Check("Ledger: refusal takes nothing", ledger.TryTake("ITFO_APPLE", 2));
        Check("Ledger: empty", !ledger.TryTake("ITFO_APPLE", 1));
        Check("Ledger: unknown item", !ledger.TryTake("ITMI_GOLD", 1));
        ledger.Add("ITMI_GOLD", 5);
        Check("Ledger: zero and negative", !ledger.TryTake("ITMI_GOLD", 0) && !ledger.TryTake("ITMI_GOLD", -5));
    }
}
