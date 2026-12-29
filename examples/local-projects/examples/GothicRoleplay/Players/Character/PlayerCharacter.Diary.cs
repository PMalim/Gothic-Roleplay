using GothicRoleplay.Players.Diary;

namespace GothicRoleplay.Players;

/// <summary>Everything that changes in the character lands in its diary.</summary>
public sealed partial class PlayerCharacter
{
    /// <summary>What happened since the last save.</summary>
    public PlayerDiary Diary { get; init; } = new(new DiaryCauses());

    /// <summary>Call it when the saved state is already here.</summary>
    public void OpenDiary()
    {
        if (Diary.IsOpen)
        {
            return;
        }

        Diary.Open();
        Relations.Changed += Diary.Note;
        Missions.Changed += (mission, kind) => Diary.Note(kind, mission, 1, 1);
        Memory.Changed += (fact, before, after) =>
        {
            if (FactKinds.Of(fact) is { } known)
            {
                Diary.Note(known.Kind, known.Subject, after - before, after);
            }
        };
    }

    /// <summary>The state to save, on top of a record with the place and the body.</summary>
    public PlayerRecord Fill(PlayerRecord record) => record with
    {
        PlaySeconds = PlaySeconds,
        Description = Description,
        Home = Home,
        Calling = Calling,
        People = [.. People.Values],
        Npcs = [.. Relations.Npcs],
        Communities = new Dictionary<string, int>(Relations.Communities),
        Vendettas = [.. Relations.Vendettas],
        Recipes = [.. Recipes],
        Missions = Missions.Save(),
        Memory = [.. Memory.Entries],
        Raised = new Dictionary<Items.PlayerAttribute, int>(Raised),
    };
}
