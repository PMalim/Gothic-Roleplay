using System.Globalization;

namespace GothicRoleplay.Nodes;

/// <summary>
/// A reference to a target in node parameters: <c>enemy</c> / <c>bb:enemy</c> (a value of the agent: a character or a
/// position), <c>global:alarm</c> (the blackboard of the world), <c>home</c> (where it appeared), <c>at:id</c> (a place from
/// places.json), <c>point:x,y,z</c> (coordinates), <c>here</c> (the present position).
/// </summary>
public readonly record struct TargetRef(string Text)
{
    public static TargetRef Parse(string text, NodeArgs args)
    {
        if (string.IsNullOrWhiteSpace(text)) throw args.Error(Tr("empty target."));
        TargetRef target = new(text.Trim());
        if (target.IsPoint && target.Point() is null) throw args.Error(Tr($"the target '{text}' is not 'point:x,y,z'."));
        return target;
    }

    /// <summary>Coordinates read once: a routine asks for them in every step.</summary>
    private readonly Position? point = PointIn(Text);

    private bool IsPoint => Text.StartsWith("point:", StringComparison.OrdinalIgnoreCase);

    private Position? Point() => point;

    private static Position? PointIn(string text)
    {
        if (!text.StartsWith("point:", StringComparison.OrdinalIgnoreCase)) return null;
        float[] numbers = [.. text[6..].Split(',').Select(part => float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : float.NaN)];
        return numbers.Length == 3 && numbers.All(float.IsFinite) ? new Position(numbers[0], numbers[1], numbers[2]) : null;
    }

    /// <summary>The character, when the target is one (to chase or attack).</summary>
    public Character? Character(NpcAgent agent, BtContext context) => Read(agent, context) as Character;

    public Position? Position(NpcAgent agent, BtContext context)
    {
        string text = Text;
        if (text.Equals("home", StringComparison.OrdinalIgnoreCase)) return agent.Spec.Home;
        if (text.Equals("here", StringComparison.OrdinalIgnoreCase)) return agent.Position;
        if (IsPoint) return Point();
        if (text.StartsWith("at:", StringComparison.OrdinalIgnoreCase))
            return agent.Director.Content.Places.Find(text[3..])?.Center;
        return Read(agent, context) switch
        {
            Position position => position,
            Character character => agent.Director.PositionOf(character),
            _ => null,
        };
    }

    private object? Read(NpcAgent agent, BtContext context)
    {
        string text = Text;
        if (text.StartsWith("bb:", StringComparison.OrdinalIgnoreCase)) return context.Board.Get(text[3..]);
        if (text.StartsWith("global:", StringComparison.OrdinalIgnoreCase)) return context.Global.Get(text[7..]);
        object? value = context.Read(text);
        if (value is Character character && !agent.Director.IsAlive(character)) return null;
        return value;
    }

    public override string ToString() => Text;
}
