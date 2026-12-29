using GothicOnline.Network;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Names, relations and notes given to other players.</summary>
public sealed partial class Gamemode
{
    private const string NoRelation = "stranger";
    private const int NameLength = 28;
    private const int NoteLength = 120;
    private const int RelationLength = 32;
    private static readonly PacketLimits PersonLimits = new(maximumBytes: 512, messagesPerSecond: 5);

    /// <summary>
    /// What a player knows about another. An empty entry is sent too: the client then returns what it remembers locally.
    /// </summary>
    private void SendMemory(Player receiver, PlayerId about)
    {
        if (!TryCharacter(receiver, out PlayerCharacter? character) || !character.IsLoaded)
        {
            return;
        }

        string key = identityKeys[about];
        KnownPerson person = character.People.GetValueOrDefault(key) ?? new KnownPerson(key, "", NoRelation, "");
        server.Network.Send(receiver, new PersonMemoryMessage(key, person.Name, person.Relation, person.Note));
    }

    private void RememberPerson(Player player, PersonMemoryMessage message)
    {
        if (!TryCharacter(player, out PlayerCharacter? character) || !character.IsLoaded)
        {
            return;
        }

        bool met = character.People.ContainsKey(message.Key) || identityKeys.ContainsValue(message.Key);
        if (!met || message.Key == character.Key)
        {
            return;
        }

        var person = new KnownPerson(
            message.Key,
            PlainText.Clean(message.Name, NameLength),
            PlainText.Clean(message.Relation, RelationLength),
            PlainText.Clean(message.Note, NoteLength));
        bool isEmpty = person.Name.Length == 0 && person.Note.Length == 0 && person.Relation is NoRelation or "";

        if (character.Remember(person, isEmpty))
        {
            SavePlayer(player, character);
        }
    }
}
