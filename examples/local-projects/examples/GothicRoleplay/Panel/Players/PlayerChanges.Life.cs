using GothicRoleplay.Items;
using GothicRoleplay.Life;
using GothicRoleplay.Missions;
using GothicRoleplay.Panel.Http;
using GothicRoleplay.Players;

namespace GothicRoleplay.Panel.Players;

/// <summary>Missions and everyday life.</summary>
internal sealed partial class PlayerChanges
{
    private string StartMission(PlayerCharacter character, string id)
    {
        if (content.Missions.Find(id) is not { } mission || !MissionSteps.Start(character, id, mission, again: true))
        {
            throw new PanelException(Tr("There is no such mission or the player already has it."));
        }

        return Tr($"mission '{mission.Title}' started");
    }

    /// <summary>Without the reward: the administrator can give it separately.</summary>
    private string FinishMission(PlayerCharacter character, string id)
    {
        if (content.Missions.Find(id) is not { } mission)
        {
            throw new PanelException(Tr("There is no such mission or the player already has it."));
        }

        character.Missions.Accept(id, again: true);
        MissionSteps.Finish(character, id);
        return Tr($"mission '{mission.Title}' finished");
    }

    private string ForgetMission(PlayerCharacter character, string mission)
    {
        if (!character.Missions.Forget(mission))
        {
            throw new PanelException(Tr("The player does not have this mission."));
        }

        character.Memory.ForgetAll(MissionGoals.FactsOf(mission));
        character.Memory.Forget(MissionBook.DoneFact(mission));
        return Tr($"mission '{content.Missions.Find(mission)?.Title ?? mission}' anew");
    }

    private string ChangeLife(PlayerCharacter character, PanelRequest request)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var life = new PlayerLife(character.Memory, content.Life.Rules);
        switch (request.Text("act"))
        {
            case "experience":
                int gained = life.Earn(Math.Clamp(request.Number("value"), 0, MostPoints) - life.Experience, now);
                character.Raise(PlayerAttribute.MaxHealth, gained * content.Life.Rules.Levels.Health);
                return Tr($"experience {life.Experience}, level {life.Level}");

            case "points":
                life.ChangePoints(Math.Clamp(request.Number("value"), 0, MostItems) - life.Points, now);
                return Tr($"learning points {life.Points}");

            case "fine":
                string fined = request.DemandText("community");
                string finedLabel = LabelOf(fined);
                life.SetFine(fined, request.Number("value"), now);
                return Tr($"fine {finedLabel} = {life.FineIn(fined)}");

            case "wage":
                string payer = request.DemandText("community");
                string payerLabel = LabelOf(payer);
                life.SetWage(payer, Math.Clamp(request.Number("value"), 0, MostPoints), now);
                return Tr($"pay waiting {payerLabel} = {life.WageIn(payer)}");

            case "food":
                life.Eat(Math.Clamp(request.Number("value"), 0, 100) - (int)Math.Round(life.Food), now);
                return Tr($"satiety {Math.Round(life.Food)}");

            case "cure":
                life.Cure();
                return Tr("wounds and fever cured");

            case "release":
                life.Release(now);
                return Tr("released from the cell");

            case "horse":
                return ChangeHorse(life, request.Text("npc"), now);

            default:
                throw new PanelException(Tr($"Unknown action '{request.Text("act")}'."));
        }
    }

    public static bool IsHorse(WorldData.Resident resident) => resident.Instance.Contains("HORSE", StringComparison.OrdinalIgnoreCase);

    private string ChangeHorse(PlayerLife life, string npc, DateTimeOffset now)
    {
        if (npc.Length == 0)
        {
            life.LoseHorse();
            return Tr("no horse");
        }

        if (content.Khorinis.Find(npc) is not { } horse || !IsHorse(horse))
        {
            throw new PanelException(Tr("There is no such character."));
        }

        life.TakeHorse(npc, now);
        return Tr($"own horse: {horse.Name}");
    }
}
