using GothicRoleplay.Rules;

namespace GothicRoleplay.Missions;

/// <summary>
/// Checks missions and fields before they are loaded. An error rejects the change, a warning goes to the log and the panel.
/// </summary>
public static class MissionCheck
{
    /// <param name="catalog">Known items, characters, dialogues and communities.</param>
    /// <param name="groups">Professions and factions that can be the target of "kills".</param>
    public static void Demand(MissionBook book, RuleCatalog catalog, IReadOnlyCollection<string>? groups = null)
    {
        foreach ((string id, ItemField field) in book.Fields)
        {
            Within(Tr($"field '{id}'"), () =>
            {
                Demand(field.Points.Count > 0 && field.Points.TrueForAll(point => point.Length == 3), Tr("needs points [x, y, z]"));
                RuleCatalog.Demand([field.Item], catalog.Items, Tr("item"));
                if (field.Work is { } work)
                {
                    string? problem = work.Problem();
                    Demand(problem is null, problem ?? "");
                    RuleCatalog.Demand([work.Tool], catalog.Items, Tr("item"));
                    work.Pay?.Check(catalog);
                }

                RuleCatalog.Demand(field.Owner.Length > 0 ? [field.Owner] : [], catalog.Communities, Tr("community"));
                Demand(field.RespawnSeconds >= 1 && field.WorkRadius > 0, Tr("'respawnSeconds' and 'workRadius' must be greater than zero"));
            });
        }

        foreach ((string id, MissionDefinition mission) in book.Missions)
        {
            Within(Tr($"mission '{id}'"), () =>
            {
                Demand(mission.Title.Length > 0, Tr("the title ('title') is missing"));
                DemandGoals(mission, catalog, groups ?? []);
                DemandItems(mission.Reward.Items, catalog);
                mission.Repeat?.Check();
                Demand(mission.Field.Length == 0 || book.Fields.ContainsKey(mission.Field), Tr($"there is no field '{mission.Field}'"));
            });
        }
    }

    /// <summary>Missions one cannot get or hand in. Not an error: the dialogue is often made after the mission.</summary>
    /// <param name="actions">Actions of all dialogues.</param>
    public static IEnumerable<string> Warnings(MissionBook book, IReadOnlyCollection<StoryActions> actions)
    {
        foreach ((string id, MissionDefinition mission) in book.Missions)
        {
            if (!actions.Any(action => action.Starts(id)))
            {
                yield return Tr($"Nobody gives the mission '{mission.Title}': add the action 'startMission' to a dialogue.");
            }

            if (!actions.Any(action => action.Finishes(id)))
            {
                yield return Tr($"The mission '{mission.Title}' cannot be handed in: add the action 'finishMission' to a dialogue.");
            }
        }
    }

    private static void DemandGoals(MissionDefinition mission, RuleCatalog catalog, IReadOnlyCollection<string> groups)
    {
        DemandItems(mission.Needs, catalog);
        foreach (MissionKills kills in mission.Kills)
        {
            Demand(kills.Target.Length > 0 && kills.Name.Length > 0 && kills.Count > 0, Tr("'kills' needs 'target', 'name' and 'count' greater than zero"));
            DemandPeople([kills.Target], catalog, groups);
        }

        DemandFinds(mission, catalog, groups);
        foreach (MissionCraft craft in mission.Crafts)
        {
            Demand(craft.Recipe.Length > 0 && craft.Name.Length > 0 && craft.Count > 0, Tr("'crafts' needs 'recipe', 'name' and 'count' greater than zero"));
            RuleCatalog.Demand([craft.Recipe], catalog.Book.Recipes.Keys, Tr("recipe"));
        }

        catalog.DemandDialogues(mission.Tasks.Keys);
        foreach ((string dialogue, string text) in mission.Tasks)
        {
            Demand(text.Length > 0, Tr($"the task '{dialogue}' has no description for the journal"));
        }
    }

    private static void DemandFinds(MissionDefinition mission, RuleCatalog catalog, IReadOnlyCollection<string> groups)
    {
        foreach (MissionFind find in mission.Finds)
        {
            RuleCatalog.Demand([find.Item], catalog.Items, Tr("item"));
            Demand(find.Model.Length > 0 && find.Reach > 0, Tr("'finds' needs 'model', and 'reach' greater than zero"));
            int hidden = mission.Finds.Count(other => other.Item.Equals(find.Item, StringComparison.OrdinalIgnoreCase));
            Demand(mission.Needs.GetValueOrDefault(find.Item) == hidden, Tr($"'needs' must ask for '{find.Item}' as many times as 'finds' hides it ({hidden})"));
            if (find.Guard is { } guard)
            {
                Demand(guard.Who.Length > 0, Tr("needs 'who'"));
                catalog.DemandNpc(guard.Who);
            }
        }
    }

    private static void DemandPeople(IEnumerable<string> people, RuleCatalog catalog, IReadOnlyCollection<string> groups)
    {
        foreach (string who in people.Where(who => !groups.Contains(who, StringComparer.OrdinalIgnoreCase)))
        {
            catalog.DemandNpc(who);
        }
    }

    private static void DemandItems(IEnumerable<KeyValuePair<string, int>> items, RuleCatalog catalog)
    {
        foreach ((string item, int amount) in items)
        {
            RuleCatalog.Demand([item], catalog.Items, Tr("item"));
            Demand(amount > 0, Tr($"'{item}' needs an amount greater than zero"));
        }
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }

    private static void Within(string where, Action check)
    {
        try
        {
            check();
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"{where}: {error.Message}.", error);
        }
    }
}
