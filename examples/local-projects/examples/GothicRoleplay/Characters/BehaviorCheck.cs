using GothicRoleplay.Rules;

namespace GothicRoleplay.Characters;

/// <summary>
/// Checks blocks and lists of behaviours before they are loaded. Whether the tree builds is checked by
/// AgentDirector.Validate.
/// </summary>
/// <param name="trees">Known trees.</param>
/// <param name="places">Ids of places from places.json.</param>
public sealed class BehaviorCheck(BlockBook blocks, RuleCatalog catalog, IReadOnlyCollection<string> trees, IReadOnlyCollection<string> places)
{
    public void DemandBlocks()
    {
        foreach ((string id, BehaviorBlock block) in blocks.Blocks)
        {
            Within(Tr($"{BlockBook.FileName}, '{id}'"), () =>
            {
                Demand(!string.IsNullOrEmpty(block.Name), Tr("'name' is missing"));
                DemandBody(block);
            });
        }
    }

    public void DemandList(string owner, IEnumerable<CharacterBehavior> behaviors)
    {
        int number = 0;
        foreach (CharacterBehavior behavior in behaviors)
        {
            number++;
            Within($"{owner}, behaviour {number}", () =>
            {
                if (behavior.Block is not { } block)
                {
                    DemandBody(behavior);
                    return;
                }

                RuleCatalog.Demand([block], blocks.Blocks.Keys, Tr("behaviour block"));
                Demand(behavior.Tree is null && behavior.When is null && !behavior.HasSteps && behavior.Every is null, Tr("an attached block can only change 'with'; to change the rest, make an own behaviour"));
            });
        }
    }

    private void DemandBody(BehaviorBody body)
    {
        bool hasTree = !string.IsNullOrEmpty(body.Tree);
        Demand(hasTree || body.HasSteps, Tr("does nothing: add at least one step in 'do' or choose a ready tree"));
        Demand(!hasTree || !body.HasSteps, Tr("has both steps and a tree, but can only have one of them"));
        if (hasTree)
        {
            RuleCatalog.Demand([body.Tree!], trees, Tr("such tree"));
            Demand(body.When is null && body.Every is null, Tr("conditions of a tree are in the tree, so no 'when' and 'every'"));
            return;
        }

        Demand(body.Every is null or >= 0, Tr("'every' cannot be negative"));
        body.When?.Check();
        foreach (Own.BehaviorStep step in body.Do!)
        {
            step.Check();
            RuleCatalog.Demand(new[] { step.Tree }.OfType<string>(), trees, Tr("such tree"));
            RuleCatalog.Demand(new[] { step.GoTo }.OfType<string>(), places, Tr("place"));
            RuleCatalog.Demand(new[] { step.UseItem }.OfType<string>(), catalog.Items, Tr("item"));
        }
    }

    private static void Within(string place, Action check)
    {
        try
        {
            check();
        }
        catch (Exception error) when (error is InvalidDataException or FormatException)
        {
            throw new InvalidDataException($"{place}: {error.Message}", error);
        }
    }

    private static void Demand(bool isMet, string problem)
    {
        if (!isMet)
        {
            throw new InvalidDataException(problem);
        }
    }
}
