using GothicOnline;
using GothicRoleplay.Agents;

/// <summary>Nobody is chased for ever.</summary>
static class PursuitChecks
{
    private const string Jan = "jan", Ola = "ola";
    private static readonly PursuitRules Rules = new(2000, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30));

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);
    private static Position Spot(double x) => new((float)x, 0, 0);

    private static void Posts(Action<string, bool> check)
    {
        var post = new FightPost();
        check("Post: where it should be", post.Update(Spot(0), Spot(300), false, At(0), 2000) == Spot(0));
        check("Post: follows a walk before any fight", new FightPost() is var walker && walker.Update(Spot(9000), Spot(0), false, At(1), 2000) == Spot(0) && walker.Update(Spot(9000), Spot(900), false, At(3), 2000) == Spot(900));
        check("Post: holds in a fight", post.Update(Spot(0), Spot(2100), true, At(5), 2000) == Spot(0));
        check("Post: holds when the plan of the day changes in a fight", post.Update(Spot(9000), Spot(2100), true, At(6), 2000) == Spot(0));
        check("Post: holds on the way back", post.Update(Spot(0), Spot(2100), false, At(20), 2000) == Spot(0));
        check("Post: a new one after a long way", post.Update(Spot(9000), Spot(4000), false, At(80), 2000) == Spot(4000));
        check("Post: moves along with a walk", post.Update(Spot(9000), Spot(5000), false, At(81), 2000) == Spot(5000));
        check("Post: a fight on a walk is counted from there", post.Update(Spot(9000), Spot(5500), true, At(82), 2000) == Spot(5000));
        check("Post: at the new place", post.Update(Spot(9000), Spot(8000), false, At(90), 2000) == Spot(9000));
    }

    /// <summary>Second in which the chase ends, or null.</summary>
    private static double? EndOf(Pursuit<string> pursuit, Func<double, (string Target, double Here, double Distance)> run, double until = 120)
    {
        for (double second = 0; second <= until; second += 0.3)
        {
            (string target, double here, double distance) = run(second);
            if (pursuit.GivesUp(target, (float)distance, (float)Math.Abs(here), At(second), Rules))
            {
                return second;
            }
        }

        return null;
    }

    public static void Run(Action<string, bool> check)
    {
        check("Chase: too far from the post", EndOf(new(), t => (Jan, t * 400, 400)) is > 4.9 and < 5.5);
        check("Chase: too far also when it gains", EndOf(new(), t => (Jan, t * 400, 3000 - t * 200)) is > 4.9 and < 5.5);
        check("Chase: the target gets away", EndOf(new(), t => (Jan, t * 100, 800 + t * 200)) is > 14 and < 16);
        check("Chase: cannot get there", EndOf(new(), _ => (Jan, 0, 900)) is > 14 and < 16);
        check("Chase: running to help is not a chase", EndOf(new(), t => (Jan, t * 100, 8000 - t * 420), 18) is null);
        check("Chase: a fight on the spot goes on", EndOf(new(), t => (Jan, t % 5 * 50, 150 + t % 3 * 100)) is null);
        check("Chase: two runners do not keep it up", EndOf(new(), t => ((int)(t * 3) % 2 == 0 ? Jan : Ola, t * 400, 400)) is < 6);

        var struck = new Pursuit<string>();
        bool endedEarly = EndOf(struck, _ => (Jan, 1500, 900), 14) is not null;
        struck.Hit(Jan);
        check("Chase: a blow starts it anew", !endedEarly && !struck.GivesUp(Jan, 900, 1500, At(16), Rules) && !struck.GivesUp(Jan, 900, 1500, At(28), Rules));

        var cornered = new Pursuit<string>();
        cornered.Hit(Jan);
        check("Chase: struck past the limit it strikes back", !cornered.GivesUp(Jan, 200, 2200, At(1), Rules));
        check("Chase: still a few seconds later", !cornered.GivesUp(Jan, 200, 2200, At(7), Rules));
        check("Chase: but not without another blow", cornered.GivesUp(Jan, 200, 2200, At(12), Rules));
        cornered.Hit(Jan);
        check("Chase: and does not follow", cornered.GivesUp(Jan, 900, 2200, At(13), Rules));
        var beaten = new Pursuit<string>();
        check("Chase: whoever is beaten all the time never turns its back", EndOf(beaten, second =>
        {
            beaten.Hit(Jan);
            return (Jan, 2600, 350);
        }) is null);
        var resumed = new Pursuit<string>();
        EndOf(resumed, second => (Jan, second * 400, 400));
        resumed.Resume(Jan);
        check("Chase: called to help it goes back", !resumed.IsLeaving(Jan, 1500, At(8), Rules));
        Posts(check);

        Pursuit<string> Quit()
        {
            var pursuit = new Pursuit<string>();
            EndOf(pursuit, t => (Jan, t * 400, 400));
            return pursuit;
        }

        check("Return: does not see him", Quit().IsLeaving(Jan, 1000, At(20), Rules) && !Quit().IsLeaving(Ola, 1000, At(20), Rules));
        check("Return: over after a while", !Quit().IsLeaving(Jan, 1000, At(60), Rules));
        check("Return: whoever comes close is seen", Quit().IsLeaving(Jan, 200, At(9), Rules) && !Quit().IsLeaving(Jan, 200, At(20), Rules));
        Pursuit<string> hit = Quit();
        hit.Hit(Jan);
        check("Return: strikes back", !hit.IsLeaving(Jan, 1000, At(10), Rules));
    }
}
