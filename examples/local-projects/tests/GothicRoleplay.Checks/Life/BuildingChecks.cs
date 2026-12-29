using System.Text.Json;
using GothicOnline;
using GothicRoleplay;
using GothicRoleplay.Building;
using GothicRoleplay.Definitions;
using GothicRoleplay.Generation;
using GothicRoleplay.Storage;

/// <summary>Objects placed with the F4 editor: the file, mistakes in it, messages and stations.</summary>
internal static class BuildingChecks
{
    private static readonly BuiltThing Anvil = new() { Kind = BuiltKind.Mob, Model = "BSANVIL_OC.MDS", Name = "MOBNAME_ANVIL", X = 1000, Y = 50, Z = -2000, Yaw = 90 };

    public static void Run(string behaviors, Action<bool, string> check)
    {
        CheckFile(check);
        CheckMessages(check);
        CheckContent(behaviors, check);
    }

    private static void CheckFile(Action<bool, string> check)
    {
        string one = BuiltFile.Write(null, "bsanvil_oc-1", Anvil);
        string two = BuiltFile.Write(one, "smoke-1", new BuiltThing { Kind = BuiltKind.Effect, Model = "FIRE_SMOKE.PFX", IsSolid = false });
        BuiltBook book = Read(two);
        check(book.Things.Count == 2 && book.Things["bsanvil_oc-1"] == Anvil, "building: an object comes back from the file the same");
        check(Read(BuiltFile.Write(two, "smoke-1", null)).Things.Keys.Single() == "bsanvil_oc-1", "building: one object can be removed");
        BuiltBook turned = Read(BuiltFile.Write(two, "bsanvil_oc-1", Anvil with { Yaw = 0 }));
        check(turned.Things["bsanvil_oc-1"].Yaw == 0, "building: turning back to zero is saved");
        check(BuiltFile.FreeId("BENCH_3_OC.ASC", id => id == "bench_3_oc-1") == "bench_3_oc-2", "building: a free id");
        check(book.Stations.Single() is { Scheme: "BSANVIL", X: 1000 }, "building: only mobs are stations");
    }

    private static BuiltBook Read(string text) => JsonSerializer.Deserialize<BuiltBook>(text, Json.Options)!;

    private static void CheckMessages(Action<bool, string> check)
    {
        BuiltMessage empty = BuiltWorld.Describe(new BuiltBook()).Single();
        check(empty.IsWhole && empty.Ids.Length == 0, "building: an empty world still clears the old one");
        var book = new BuiltBook();
        for (int i = 0; i < 95; i++)
        {
            book.Things[$"anvil-{i}"] = Anvil with { X = i };
        }

        BuiltMessage[] parts = [.. BuiltWorld.Describe(book)];
        check(parts.Length == 3 && parts.Count(part => part.IsWhole) == 1 && parts[0].IsWhole, "building: many objects go in parts, only the first clears");
        check(parts.Sum(part => part.Ids.Length) == 95 && parts.All(part => part.Places.Length == part.Ids.Length * 3 && part.Angles.Length == part.Ids.Length * 3), "building: every object has its place and angles");
    }

    private static void CheckContent(string behaviors, Action<bool, string> check)
    {
        ContentSet good = ContentSet.FromDirectory(behaviors);
        check(BehaviorContent.Load(good.With(BuiltBook.FileName, null)).Built.Things.Count == 0, "building: content without the file");
        BehaviorContent content = BehaviorContent.Load(good.With(BuiltBook.FileName, BuiltFile.Write(null, "a-1", Anvil)));
        var beside = new Position(1100, 60, -2000);
        check(content.Stations.IsNear("BSANVIL", beside), "building: a placed anvil works for crafting");
        content.Built.Things.Remove("a-1");
        check(!content.Stations.IsNear("BSANVIL", beside), "building: a removed one does not");

        bool Fails(BuiltThing thing)
        {
            try
            {
                BehaviorContent.Load(good.With(BuiltBook.FileName, BuiltFile.Write(null, "a-1", thing)));
                return false;
            }
            catch (InvalidDataException error)
            {
                return error.Message.Contains("things.a-1", StringComparison.Ordinal);
            }
        }

        check(Fails(Anvil with { Model = "../secret" }), "building: a wrong model");
        check(Fails(Anvil with { Model = "FIRE.PFX" }), "building: an effect as a mob");
        check(Fails(Anvil with { Scale = 0 }), "building: no size");
        check(Fails(Anvil with { X = 9_000_000 }), "building: outside the world");
    }
}
