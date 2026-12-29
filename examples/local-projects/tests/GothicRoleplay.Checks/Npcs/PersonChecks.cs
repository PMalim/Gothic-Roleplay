using GothicOnline;
using GothicOnline.Api;
using GothicRoleplay.Generation;
using GothicRoleplay.Npcs;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Rules;
using GothicRoleplay.WorldData;

/// <summary>Own people from behaviors/npcs/ and the files made by /stworz and the panel.</summary>
static class PersonChecks
{
    public static void Run(BehaviorContent content, Action<string, bool> check)
    {
        check("Keys: prefix ends on a word", NpcKey.Matches("bau_950_lobart", "bau_950") && NpcKey.Matches("npc:jan", "npc:jan") && !NpcKey.Matches("npc:janek", "npc:jan") && !NpcKey.Matches("x", ""));
        Resident? mirka = content.Khorinis.Find("npc:bau_5001_mirka");
        check("Mirka: lives with the others", mirka is { IsCustom: true, Name: "Mirka", Armor: "ITAR_BAUBABE_L" } && mirka.TaskAt(12 * 60).Activity == "S_LGUARD" && mirka.TaskAt(60).IsSleep);
        Mistakes(content, check);
        Files(content, check);
    }

    private static void Mistakes(BehaviorContent content, Action<string, bool> check)
    {
        void Refuses(string name, Func<NpcDefinition> read, string hint)
        {
            try
            {
                var book = new NpcBook(new Dictionary<string, NpcDefinition> { ["jan"] = read() });
                book.Check(content.Catalog, content.Blocks.Professions.Keys, content.Settings.Factions.Keys, ["FAC_LOBART"]);
                check($"Person refused: {name}", hint.Length == 0);
            }
            catch (InvalidDataException error)
            {
                check($"Person refused: {name} ({error.Message})", hint.Length > 0 && error.Message.StartsWith("npcs/jan.json") && error.Message.Contains(hint));
            }
        }

        NpcDefinition Npc(string rest) => NpcBook.Read("jan", $$"""{ "name": "Jan", "label": "Chłop", "faction": "FAC_LOBART", "day": [{ "x": 1, "y": 2, "z": 3 }]{{rest}} }""");
        Refuses("correct one passes", () => Npc(""), "");
        Refuses("the old way of writing talks", () => Npc(", \"dialogue\": {}"), "dialogue");
        Refuses("goods belong to markets", () => Npc(""", "goods": { "ITFO_BEER": 1 } """), "goods");
        Refuses("unknown activity", () => NpcBook.Read("jan", """{ "name": "J", "label": "L", "faction": "FAC_LOBART", "day": [{ "do": [{ "mob": "STOWE" }] }] }"""), "STOVE");
        Refuses("unknown faction", () => NpcBook.Read("jan", """{ "name": "J", "label": "L", "faction": "FAC_LOBAR", "day": [{}] }"""), "FAC_LOBART");
        Refuses("no place", () => NpcBook.Read("jan", """{ "name": "J", "label": "L", "faction": "FAC_LOBART" }"""), "day");
    }

    private static void Files(BehaviorContent content, Action<string, bool> check)
    {
        var draft = new NpcDraft("Jan \"Kulas\"", "FAC_LOBART", new PlayerVisual("HUM_BODY_NAKED0", 1, "HUM_HEAD_PONY", 18, 0, 0), null, "ITAR_BAU_L", new Position(10.4f, 20, -30), 90);
        string text = NpcTemplate.Write("jan", draft);
        NpcDefinition npc = NpcBook.Read("jan", text);
        var book = new NpcBook(new Dictionary<string, NpcDefinition> { ["jan"] = npc });
        book.Check(content.Catalog, content.Blocks.Professions.Keys, content.Settings.Factions.Keys, ["FAC_LOBART"]);
        Resident person = book.Residents(content.Khorinis).Single();
        check("New person: ready to use", npc.Name == "Jan \"Kulas\"" && person is { Key: "npc:jan", Armor: "ITAR_BAU_L", Melee: null });
        check("New person: always at the place", person.TaskAt(0).X == 10 && person.TaskAt(1439).X == 10);
        check("New person: own face", person.Look!.Over(null) is { HeadTxt: 18, HeadModel: "HUM_HEAD_PONY" });
        check("Look: only the face changed", new NpcLook { Like = "X", Face = 5 }.Over(draft.Look) is { HeadTxt: 5, BodyTxt: 1 } && new NpcLook { Like = "X" }.Over(draft.Look) == draft.Look);

        string moved = NpcFileEdit.Move(text, 0, new Position(-1, -2.6f, 3000), 45)!;
        NpcTask task = NpcBook.Read("jan", moved).Day[0];
        check("Moved person: new place", (task.X, task.Y, task.Z, task.Angle) == (-1f, -3f, 3000f, 45f));
        check("Moved person: the rest stays", moved.Split('\n').Length == text.Split('\n').Length && moved.Contains("// The day.") && NpcFileEdit.Move(text, 7, default, 0) is null);
        check("Moved person: same body", !person.HasOtherBody(person with { Day = [] }) && person.HasOtherBody(person with { Name = "Ola" }));
        foreach ((string file, string wanted) in GeneratedFiles.All())
        {
            check($"Generated file is current: {Path.GetFileName(file)} (dotnet run --project tests/GothicRoleplay.Checks -- docs)", File.ReadAllText(file).ReplaceLineEndings("\n") == wanted);
        }
    }
}
