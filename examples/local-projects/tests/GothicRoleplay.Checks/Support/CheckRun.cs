using System.Diagnostics;

/// <summary>One check: its name, whether it is met, and what was found instead.</summary>
internal delegate void CheckThat(string name, bool isMet, string detail = "");

/// <summary>Counts checks and writes those that failed.</summary>
internal sealed class CheckRun
{
    /// <summary>A longer silence between two checks is worth a line.</summary>
    private const double SlowSeconds = 1.5;

    private readonly Stopwatch sinceLast = Stopwatch.StartNew();
    private int failed;
    private int passed;

    public void Check(string name, bool isMet, string detail = "")
    {
        if (sinceLast.Elapsed.TotalSeconds > SlowSeconds)
        {
            Console.WriteLine($"slow: {sinceLast.Elapsed.TotalSeconds:0.0} s before '{name}'");
        }

        sinceLast.Restart();
        if (isMet)
        {
            passed++;
            return;
        }

        failed++;
        Console.WriteLine($"FAIL {name}{(detail.Length > 0 ? ": " + detail : "")}");
    }

    /// <returns>The exit code of the program.</returns>
    public int Summary()
    {
        Console.WriteLine(failed == 0 ? $"OK: {passed} checks passed." : $"{failed} of {passed + failed} checks FAILED.");
        return failed == 0 ? 0 : 1;
    }
}
