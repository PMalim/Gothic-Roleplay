using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Jobs players give each other on the notice board.</summary>
public sealed partial class Gamemode
{
    private bool PinNotice(Player player, string title, string text, int reward)
    {
        NoticeRules rules = LifeBook.Rules.Board;
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return false;
        }

        if (title.Length == 0 || text.Length == 0)
        {
            Notify(player, Tr("Write a title and what is to be done."));
            return false;
        }

        if (notices.Values.Count(notice => notice.AuthorKey == character.Key) >= rules.Most)
        {
            Notify(player, Tr($"You already have {rules.Most} notices here. Take one down first."));
            return false;
        }

        if (reward > Notice.MostReward || !TryPay(player, reward))
        {
            return false;
        }

        var notice = new Notice(NextId(notices), character.Key, character.Nickname, title, text, reward, "", "", DateTimeOffset.UtcNow);
        notices[notice.Id] = notice;
        store?.SaveNotice(notice);
        SavePlayer(player, character);
        return true;
    }

    private void ChangeNotice(Player player, Notice notice, string action)
    {
        if (!TryCharacter(player, out PlayerCharacter? character))
        {
            return;
        }

        switch (action)
        {
            case "take":
                Keep(notice with { TakerKey = character.Key, Taker = character.Nickname });
                Write(notice.AuthorKey, character.Nickname, Tr($"I am taking your job: {notice.Title}."), 0);
                break;

            case "leave":
                Keep(notice with { TakerKey = "", Taker = "" });
                break;

            case "pay":
                Remove(notice);
                Write(notice.TakerKey, notice.Author, Tr($"Job done: {notice.Title}. Here is your pay."), notice.Reward);
                break;

            case "remove":
                Remove(notice);
                if (notice.IsTaken)
                {
                    Write(notice.TakerKey, notice.Author, Tr($"The job is no longer needed: {notice.Title}."), 0);
                }

                if (notice.Reward > 0)
                {
                    GiveItem(player, Gold, notice.Reward);
                }

                SavePlayer(player, character);
                break;
        }
    }

    /// <summary>Old notices fall off, and the gold returns to the author in a letter.</summary>
    private void DropOldNotices()
    {
        DateTimeOffset oldest = DateTimeOffset.UtcNow - TimeSpan.FromDays(LifeBook.Rules.Board.Days);
        foreach (Notice notice in notices.Values.Where(notice => notice.CreatedAt < oldest).ToArray())
        {
            Remove(notice);
            Write(notice.AuthorKey, Tr("Notice board"), Tr($"The wind has torn your notice down: {notice.Title}."), notice.Reward);
        }
    }

    private void Keep(Notice notice)
    {
        notices[notice.Id] = notice;
        store?.SaveNotice(notice);
    }

    private void Remove(Notice notice)
    {
        notices.Remove(notice.Id);
        store?.DeleteNotice(notice.Id);
    }
}
