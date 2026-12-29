using GothicRoleplay.Life;
using GothicRoleplay.Persistence;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Letters: they reach also those who are not on the server now.</summary>
public sealed partial class Gamemode
{
    private IEnumerable<Letter> LettersOf(string player) => letters.Values.Where(letter => letter.ToKey == player);

    private void TellAboutLetters(Player player)
    {
        if (TryCharacter(player, out PlayerCharacter? character) && LettersOf(character.Key).Count() is > 0 and var waiting)
        {
            Notify(player, Tr($"Letters waiting for you at the notice board: {waiting}."));
        }
    }

    private void Write(string toKey, string from, string text, int gold)
    {
        var letter = new Letter(NextId(letters), toKey, from, text, gold, DateTimeOffset.UtcNow);
        letters[letter.Id] = letter;
        store?.SaveLetter(letter);
        if (server.Players.FirstOrDefault(player => identityKeys.GetValueOrDefault(player.Id) == toKey) is { } receiver)
        {
            TellAboutLetters(receiver);
        }
    }

    private void SendLetter(Player player, string to, string text, int gold)
    {
        if (to.Length == 0 || text.Length == 0)
        {
            Notify(player, Tr("Write whom the letter is for and what it says."));
            return;
        }

        if (characters.Values.FirstOrDefault(character => character.Nickname.Equals(to, StringComparison.OrdinalIgnoreCase)) is { } present)
        {
            Post(player, present.Key, text, gold);
            return;
        }

        if (store is null)
        {
            Notify(player, Tr($"Nobody knows anyone called {to}."));
            return;
        }

        server.Run(async () =>
        {
            IReadOnlyList<KnownCharacter> found = await store.Search(to);
            KnownCharacter? receiver = found.FirstOrDefault(known => known.Nickname.Equals(to, StringComparison.OrdinalIgnoreCase));
            if (!player.IsValid)
            {
                return;
            }

            if (receiver is null)
            {
                Notify(player, Tr($"Nobody knows anyone called {to}."));
                return;
            }

            Post(player, receiver.Key, text, gold);
        });
    }

    private void Post(Player player, string toKey, string text, int gold)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        if (LettersOf(toKey).Count() >= Letter.Most)
        {
            Notify(player, Tr("Their box is full."));
            return;
        }

        if (gold > Notice.MostReward || !TryPay(player, LifeBook.Rules.Board.Stamp + gold))
        {
            return;
        }

        Write(toKey, character.Nickname, text, gold);
        SavePlayer(player, character);
        Notify(player, Tr("The letter is on its way."));
    }

    private void TakeGold(Player player, Letter letter)
    {
        Letter empty = letter with { Gold = 0 };
        letters[letter.Id] = empty;
        store?.SaveLetter(empty);
        using var _ = causes.Begin("letter", letter.From);
        GiveItem(player, Gold, letter.Gold);
        SaveNow(player);
    }

    private void Burn(Letter letter)
    {
        letters.Remove(letter.Id);
        store?.DeleteLetter(letter.Id);
    }
}
