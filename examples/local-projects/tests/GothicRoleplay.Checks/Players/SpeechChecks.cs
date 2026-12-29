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

/// <summary>Texts of players and the range of speech.</summary>
internal static class SpeechChecks
{
    public static void Run(CheckThat Check)
    {
        Texts(Check);
    }

    private static void Texts(CheckThat Check)
    {
        Check("Text: control characters and length", PlainText.Clean(" a\nb\0c ", 4) == "a b" && PlainText.Clean("\t", 5) == "");
        Check("Text: lines of a description", PlainText.CleanLines("\n tall \r\n\n\n\nthin\0man\n", 100, 20) == "tall\n\nthin man");
        Check("Text: limits of a description", PlainText.CleanLines("a\nb\nc", 100, 2) == "a\nb" && PlainText.CleanLines("abc\ndef", 5, 20) == "abc\nd");
        var speech = new SpeechSettings();
        Check("Speech: ranges", Gamemode.RangeOf(SpeechMode.Whisper, speech) < Gamemode.RangeOf(SpeechMode.Say, speech)
            && Gamemode.RangeOf(SpeechMode.Say, speech) < Gamemode.RangeOf(SpeechMode.Shout, speech));
        Check("World: the same world is not loaded again", Gamemode.IsSameWorld("newworld/newworld.zen", "NEWWORLD\\NEWWORLD.ZEN")
            && !Gamemode.IsSameWorld("OLDWORLD\\OLDWORLD.ZEN", "NEWWORLD\\NEWWORLD.ZEN") && !Gamemode.IsSameWorld(null, "NEWWORLD\\NEWWORLD.ZEN"));
        Check("Speech: OOC is heard like talking, and the dead may write it", Gamemode.RangeOf(SpeechMode.Ooc, speech) == speech.Say
            && !Gamemode.NeedsVoice(SpeechMode.Ooc) && !Gamemode.NeedsVoice(SpeechMode.Global) && Gamemode.NeedsVoice(SpeechMode.Whisper));
    }
}
