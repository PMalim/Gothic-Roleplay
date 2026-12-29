namespace GothicRoleplay.Life;

public enum LockTurn
{
    /// <summary>The pin holds and the next one waits.</summary>
    Held,
    Opened,
    /// <summary>All pins fell back.</summary>
    Slipped,
    /// <summary>They fell back and the pick is broken.</summary>
    Broken,
}

/// <summary>A lock opened as in Gothic: a fixed order of turns to the left and to the right. A mistake starts it over.</summary>
public sealed class LockWork
{
    private readonly bool[] turns;

    public LockWork(int pins, Random random) =>
        turns = [.. Enumerable.Range(0, Math.Max(1, pins)).Select(_ => random.Next(2) == 1)];

    public int Pins => turns.Length;

    /// <summary>How many pins hold now.</summary>
    public int Held { get; private set; }

    /// <param name="roll">From 0 to 1; below <paramref name="breakChance"/> a mistake breaks the pick.</param>
    public LockTurn Turn(bool isRight, double roll, double breakChance)
    {
        if (turns[Held] != isRight)
        {
            Held = 0;
            return roll < breakChance ? LockTurn.Broken : LockTurn.Slipped;
        }

        Held++;
        if (Held < Pins)
        {
            return LockTurn.Held;
        }

        Held = 0;
        return LockTurn.Opened;
    }
}
