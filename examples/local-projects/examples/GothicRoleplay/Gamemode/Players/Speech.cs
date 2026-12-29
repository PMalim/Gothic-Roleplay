using GothicOnline.Commands;
using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>Way of speaking; the numbers are in the protocol (client: chat/modes.nut).</summary>
public enum SpeechMode : byte
{
    Say = 0,
    Whisper = 1,
    Shout = 2,
    /// <summary>To everybody on the server.</summary>
    Global = 3,
    /// <summary>Out of character, to players nearby.</summary>
    Ooc = 4,
}

/// <summary>Speech of players. Only those in range in the same world hear it; the global chat goes to everybody.</summary>
public sealed partial class Gamemode
{
    private const int SpeechLength = 200;

    private static readonly PacketLimits SpeechLimits = new(maximumBytes: 512, messagesPerSecond: 3);

    private void StartSpeech()
    {
        server.Network.Register<SpeechHeardMessage>();
        server.Network.On<SpeechMessage>((player, message) => Speak(player, (SpeechMode)message.Mode, message.Text), SpeechLimits);
        // Text sent by the native chat input (console, older client scripts).
        server.Events.PlayerMessage.Subscribe(e => Speak(e.Player, SpeechMode.Say, e.Message));
    }

    [Command("whisper", Aliases = ["s"], Description = "whispers, heard from close by")]
    private void Whisper(Player caller, [Rest] string text) => Speak(caller, SpeechMode.Whisper, text);

    [Command("shout", Aliases = ["k"], Description = "shouts, heard from afar")]
    private void Shout(Player caller, [Rest] string text) => Speak(caller, SpeechMode.Shout, text);

    [Command("global", Aliases = ["g"], Description = "writes to all players")]
    private void Broadcast(Player caller, [Rest] string text) => Speak(caller, SpeechMode.Global, text);

    [Command("ooc", Aliases = ["o"], Description = "writes out of character to players nearby")]
    private void SpeakOutOfCharacter(Player caller, [Rest] string text) => Speak(caller, SpeechMode.Ooc, text);

    private void Speak(Player speaker, SpeechMode mode, string text)
    {
        string clean = PlainText.Clean(text, SpeechLength);
        if (clean.Length == 0 || !Enum.IsDefined(mode))
        {
            return;
        }

        if (lobby.ContainsKey(speaker.Id))
        {
            return;
        }

        if (NeedsVoice(mode) && (!speaker.IsSpawned || speaker.IsDead))
        {
            speaker.SendMessage(Texts.Error, Tr("You are unconscious and cannot speak."));
            return;
        }

        journal.Add(mode.ToString().ToLowerInvariant(), speaker.Name, clean);
        var heard = new SpeechHeardMessage(speaker.Id.Value, (byte)mode, clean);
        float range = RangeOf(mode, director.Content.Settings.Speech);

        foreach (Player listener in server.Players)
        {
            bool hears = mode == SpeechMode.Global ? !lobby.ContainsKey(listener.Id) : CanHear(listener, speaker, range);
            if (listener.Id == speaker.Id || hears)
            {
                server.Network.Send(listener, heard);
            }
        }
    }

    /// <summary>Words of the character need it to be alive, words of the player do not.</summary>
    internal static bool NeedsVoice(SpeechMode mode) => mode is SpeechMode.Say or SpeechMode.Whisper or SpeechMode.Shout;

    internal static float RangeOf(SpeechMode mode, SpeechSettings settings) => mode switch
    {
        SpeechMode.Whisper => settings.Whisper,
        SpeechMode.Shout => settings.Shout,
        _ => settings.Say,
    };

    private static bool CanHear(Player listener, Player speaker, float range) =>
        listener.IsSpawned
        && listener.World == speaker.World
        && listener.VirtualWorld == speaker.VirtualWorld
        && listener.Position.DistanceTo(speaker.Position).Centimeters <= range;
}
