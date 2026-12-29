using GothicOnline;
using GothicRoleplay.Agents;

/// <summary>Who runs to help, and how one fights a body bigger than one's reach.</summary>
static class HelpChecks
{
    private const string Farm = "FAC_LOBART", Jan = "Jan";
    private static readonly Position Field = new(1000, 0, 0);

    private static TimeSpan At(double seconds) => TimeSpan.FromSeconds(seconds);

    public static void Run(Action<string, bool> check)
    {
        Calls(check);
        Contact(check);
    }

    private static void Calls(Action<string, bool> check)
    {
        (string, float)[] farm = [("vino", 0), ("hilda", 5000), ("maleth", 3000), ("far", 9000), ("FAC_LOBART", 4000)];
        var ground = new FightGround<string>();
        check("Help: nobody before a blow", ground.For("vino", Farm, Jan, At(0)) is null);
        IReadOnlyList<string> called = ground.Struck(Farm, Jan, Field, At(1), farm, 8000, 2);
        check("Help: the struck one and the two nearest", called.Order().SequenceEqual(["FAC_LOBART", "maleth", "vino"]));
        check("Help: they know the place", ground.For("maleth", Farm, "jan", At(2)) == Field && ground.For("hilda", Farm, Jan, At(2)) is null);
        check("Help: another player is not concerned", ground.For("maleth", Farm, "Ola", At(2)) is null);

        Position further = new(3000, 0, 0);
        check("Help: the next blow moves the place and calls nobody twice", ground.Struck(Farm, Jan, further, At(3), farm, 8000, 2).Count == 0 && ground.For("vino", Farm, Jan, At(4)) == further);
        check("Help: a dead helper is replaced", ground.Struck(Farm, Jan, further, At(5), farm.Where(member => member.Item1 != "maleth"), 8000, 2).SequenceEqual(["hilda"]));
        check("Help: over after a while", ground.For("vino", Farm, Jan, At(120)) is null);
        check("Help: a new fight calls anew", ground.Struck(Farm, Jan, Field, At(200), farm, 8000, 2).Count == 3);
        check("Help: too far to hear", !new FightGround<string>().Struck(Farm, Jan, Field, At(1), farm, 8000, 9).Contains("far"));
        ground.Forget(Jan);
        check("Help: forgotten with the player", ground.For("vino", Farm, Jan, At(201)) is null);
    }

    /// <summary>Second in which he touches the body, or null.</summary>
    private static double? Touches(BodyContact<string> contact, Func<double, float> distance, Func<double, Position> place)
    {
        for (double second = 0; second <= 10; second += 0.3)
        {
            if (contact.Push("beast", distance(second), place(second), At(second)))
            {
                return second;
            }
        }

        return null;
    }

    private static void Contact(Action<string, bool> check)
    {
        var contact = new BodyContact<string>();
        check("Body: he stops at a long body", Touches(contact, second => (float)Math.Max(320, 900 - second * 400), _ => Field) is > 2 and < 4);
        check("Body: from there he reaches it", contact.Extend("beast", 200, At(3)) is >= 320 and < 400);
        check("Body: others stay as they were", contact.Extend("man", 200, At(3)) == 200 && contact.Extend(null, 200, At(3)) == 200);
        check("Body: a wide circle stays wide", contact.Extend("beast", 450, At(3)) == 450);
        check("Body: forgotten soon", contact.Extend("beast", 200, At(20)) == 200);
        check("Body: a wall far away is not a body", Touches(new(), _ => 800, _ => Field) is null);
        check("Body: he keeps running after one that moves", Touches(new(), _ => 300, second => new Position((float)second * 400, 0, 0)) is null);
    }
}
