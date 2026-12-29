using System.Runtime.CompilerServices;
using System.Text;
using GothicRoleplay.Localization;
using GothicRoleplay.Npcs.Authoring;
using GothicRoleplay.Rules.Docs;

/// <summary>Files written from the code: hints for the editor and the tables in the docs.</summary>
static class GeneratedFiles
{
    public static IEnumerable<(string File, string Text)> All([CallerFilePath] string here = "")
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", ".."));
        yield return (Path.Combine(root, "examples", "GothicRoleplay", "behaviors", NpcSchema.FileName), NpcSchema.Write());

        string guide = Path.Combine(root, "docs", "dialogi-i-npc.md");
        yield return (guide, InPolish(root, () => RuleTables.Fill(File.ReadAllText(guide).ReplaceLineEndings("\n"))));
    }

    /// <summary>The guide is written in Polish, so its tables are too. Everything else in the checks runs in English.</summary>
    private static string InPolish(string root, Func<string> write)
    {
        Translation.Load(Path.Combine(root, "server", "gothic-roleplay", "lang", "pl.json"));
        try
        {
            return write();
        }
        finally
        {
            Translation.Clear();
        }
    }

    public static void Write()
    {
        foreach ((string file, string text) in All())
        {
            File.WriteAllText(file, text, new UTF8Encoding(false));
            Console.WriteLine(file);
        }
    }
}
