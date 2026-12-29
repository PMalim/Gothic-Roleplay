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

/// <summary>Real PostgreSQL. It uses its own schema and drops it afterwards.</summary>
internal static class DatabaseChecks
{
    public static async Task Run(string databaseFile, CheckThat Check)
    {
        string schema = "check_" + Guid.NewGuid().ToString("N");
        string plain = DatabaseSettings.ConnectionString(databaseFile)!;
        async Task Sql(string sql)
        {
            await using var connection = new Npgsql.NpgsqlConnection(plain);
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }

        AccountChecks.Rules((name, ok) => Check(name, ok));
        await Sql($"CREATE SCHEMA {schema}");
        try
        {
            string connection = plain + ";Search Path=" + schema;
            var logged = new List<string>();
            var store = new PlayerStore(new PlayerRepository(connection), logged.Add);
            Check("Database: migrations", (await store.Prepare()).Count == MigrationRunner.All().Count && MigrationRunner.All().Count > 0);
            Check("Database: migrations once", (await store.Prepare()).Count == 0);
            Check("Database: unknown player", await store.Load("nobody") is null);
            DirectoryInfo contentWork = Directory.CreateTempSubdirectory("content-checks");
            await StorageChecks.Database(connection, Path.Combine(AppContext.BaseDirectory, "../../../../../examples/GothicRoleplay/behaviors"), contentWork.FullName, (name, ok) => Check(name, ok));
            contentWork.Delete(true);

            var bond = new NpcBond { Key = "raker:vino", Name = "Vino", Label = "Parobek", Community = "FAC_LOBART", Affinity = -12, Talks = 3, Hits = 2, Kills = 1, LastTalkAt = new DateTimeOffset(2026, 12, 25, 10, 0, 0, TimeSpan.Zero) };
            var record = new PlayerRecord
            {
                Key = "abc", Nickname = "Żółć", Guild = "farmer", World = "W", X = 1.5f, Y = 2, Z = -3, Angle = 90, Health = 70, Stamina = 42.5f, PlaySeconds = 61,
                Description = "Wysoki\nz blizną", Home = "farm", Calling = "smith",
                People = [new KnownPerson("def", "Gęś'; DROP TABLE player;--", "friend", "notatka")],
                Npcs = [bond],
                Communities = new Dictionary<string, int> { ["FAC_LOBART"] = -6, ["FAC_KHORINIS"] = 4 },
                GrudgeHours = new Dictionary<string, double> { ["FAC_LOBART"] = 12.5 },
                Recipes = ["RECIPE_SWORD", "RECIPE_STEW"],
                Missions = new Dictionary<string, bool> { ["first"] = true, ["second"] = false },
                Memory = [new MemoryEntry("zna-hasło", 1, new DateTimeOffset(2026, 12, 25, 11, 30, 0, TimeSpan.Zero)), new MemoryEntry("piwa", 0, DateTimeOffset.UnixEpoch)],
                Raised = new Dictionary<PlayerAttribute, int> { [PlayerAttribute.Strength] = 3, [PlayerAttribute.MaxMana] = 5 },
            };
            store.Save(record);
            PlayerRecord? loaded = await store.Load("abc");
            Check("Database: player", loaded is { Nickname: "Żółć", Guild: "farmer", X: 1.5f, Z: -3, Angle: 90, Health: 70, Stamina: 42.5f, PlaySeconds: 61, Description: "Wysoki\nz blizną" });
            Check("Database: origin", loaded is { Home: "farm", Calling: "smith" });
            Check("Database: people", loaded!.People.Single() == record.People[0]);
            Check("Database: npc relation", loaded.Npcs.Single() == bond, loaded.Npcs.Single().ToString());
            Check("Database: communities", loaded.Communities.Count == 2 && loaded.Communities["FAC_LOBART"] == -6);
            Check("Database: grudge", loaded.GrudgeHours["FAC_LOBART"] == 12.5);

            Check("Database: recipes", loaded.Recipes.Order().SequenceEqual(["RECIPE_STEW", "RECIPE_SWORD"]));
            Check("Database: missions", loaded.Missions.Count == 2 && loaded.Missions["first"] && !loaded.Missions["second"]);
            Check("Database: memory", loaded.Memory.OrderBy(entry => entry.Value).SequenceEqual(record.Memory.OrderBy(entry => entry.Value)));
            Check("Database: raised attributes", loaded.Raised.Count == 2 && loaded.Raised[PlayerAttribute.MaxMana] == 5);

            store.Save(record with { Nickname = "Jan", People = [], Npcs = [bond with { Affinity = 5, LastTalkAt = null }], GrudgeHours = new Dictionary<string, double>() });
            store.Save(record with { Key = "second" });
            loaded = await store.Load("abc");
            Check("Database: update replaces", loaded is { Nickname: "Jan", People.Count: 0, GrudgeHours.Count: 0 } && loaded.Npcs.Single() is { Affinity: 5, LastTalkAt: null });
            Check("Database: players are separate", (await store.Load("second"))!.People.Count == 1);
            store.Save(record with { Vendettas = ["FAC_AKIL", "FAC_KHORINIS"] });
            Check("Database: vendetta", (await store.Load("abc"))!.Vendettas.Order().SequenceEqual(["FAC_AKIL", "FAC_KHORINIS"]));
            store.Save(record);
            Check("Database: vendetta ends", (await store.Load("abc"))!.Vendettas.Count == 0);
            store.SaveDeath(new NpcDeath("bau_940_akil", "Akil", "FAC_AKIL", "abc"));
            store.SaveDeath(new NpcDeath("bau_940_akil", "Akil", "FAC_AKIL", ""));
            store.SaveDeath(new NpcDeath("vlk_412_harad", "Harad", "FAC_KHORINIS", "abc"));
            Check("Database: deaths", (await store.LoadDeaths()).Order().SequenceEqual(["bau_940_akil", "vlk_412_harad"]));
            store.DeleteDeaths(["bau_940_akil"]);
            Check("Database: revived", (await store.LoadDeaths()).Single() == "vlk_412_harad");
            store.SaveSoils(new Dictionary<string, double> { ["a"] = 40, ["b"] = 12.5 });
            store.SaveSoils(new Dictionary<string, double> { ["a"] = 71 });
            Check("Database: soil of the fields", (await store.LoadSoils()) is { Count: 2 } soils && soils["a"] == 71 && soils["b"] == 12.5);
            await AccountChecks.Database(store, record, (name, ok) => Check(name, ok));
            Check("Database: clean log", logged.Count == 0, string.Join("; ", logged));
            store.Save(record with { Key = "last" });
            Check("Database: finish waits", store.Finish(TimeSpan.FromSeconds(5)) && await store.Load("last") is not null);

            await LifeStoreChecks.Run(store, (isMet, name) => Check(name, isMet));
            await PlayerEditChecks.Database(store, (name, isMet) => Check(name, isMet));
            var broken = new PlayerStore(new PlayerRepository("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=2"), logged.Add);
            bool refused = false;
            try { await broken.Load("abc"); } catch (Npgsql.NpgsqlException) { refused = true; }
            Check("Database: load without a server fails clearly", refused);
        }
        finally
        {
            await Sql($"DROP SCHEMA {schema} CASCADE");
        }
    }
}
