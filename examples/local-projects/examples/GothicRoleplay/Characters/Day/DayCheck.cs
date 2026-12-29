using GothicRoleplay.Rules;

namespace GothicRoleplay.Characters.Day;

/// <summary>Checks the steps of a routine before the game takes the content.</summary>
public static class DayCheck
{
    /// <param name="hours">E.g. "05:00-07:00", to tell which entry it is about.</param>
    public static void Demand(string hours, IEnumerable<DayStep> steps, IReadOnlyCollection<string>? items = null)
    {
        int number = 0;
        foreach (DayStep step in steps)
        {
            number++;
            try
            {
                step.Check();
                RuleCatalog.Demand(new[] { step.Mob }.OfType<string>(), [.. DayThings.Objects.Keys], Tr("object"));
                if (items is not null)
                {
                    RuleCatalog.Demand(new[] { step.Item }.OfType<string>(), items, Tr("item"));
                }
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(Tr($"routine {hours}, step {number}: {error.Message}"), error);
            }
        }
    }
}
