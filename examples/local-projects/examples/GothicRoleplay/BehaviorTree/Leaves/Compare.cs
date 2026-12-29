using System.Globalization;

namespace GothicRoleplay.BehaviorTree;

public enum CompareOp { Exists, Missing, Equal, NotEqual, Less, LessOrEqual, Greater, GreaterOrEqual }

/// <summary>Compares a value of the blackboard (like "Blackboard Condition" in Unity).</summary>
public sealed class Compare(string? name, string key, CompareOp op, object? value) : Node(name)
{
    public override bool IsConditional => true;

    protected override NodeStatus Execute(BtContext context) => Test(context.Read(key)) ? NodeStatus.Success : NodeStatus.Failure;

    private bool Test(object? actual)
    {
        switch (op)
        {
            case CompareOp.Exists: return actual is not null && actual is not false;
            case CompareOp.Missing: return actual is null || actual is false;
        }
        double? a = Blackboard.ToNumber(actual), b = Blackboard.ToNumber(value);
        if (a is not null && b is not null)
        {
            return op switch
            {
                CompareOp.Equal => Math.Abs(a.Value - b.Value) < 1e-9,
                CompareOp.NotEqual => Math.Abs(a.Value - b.Value) >= 1e-9,
                CompareOp.Less => a < b,
                CompareOp.LessOrEqual => a <= b,
                CompareOp.Greater => a > b,
                CompareOp.GreaterOrEqual => a >= b,
                _ => false,
            };
        }
        bool equal = string.Equals(Convert.ToString(actual, CultureInfo.InvariantCulture), Convert.ToString(value, CultureInfo.InvariantCulture),
            StringComparison.OrdinalIgnoreCase);
        return op switch { CompareOp.Equal => equal, CompareOp.NotEqual => !equal, _ => false };
    }

    public override string Describe() => op switch
    {
        CompareOp.Exists => key + Tr(" is there"),
        CompareOp.Missing => key + Tr(" is missing"),
        _ => $"{key} {Symbol(op)} {Blackboard.Format(value)}",
    };

    public static string Symbol(CompareOp op) => op switch
    {
        CompareOp.Equal => "==", CompareOp.NotEqual => "!=", CompareOp.Less => "<", CompareOp.LessOrEqual => "<=",
        CompareOp.Greater => ">", CompareOp.GreaterOrEqual => ">=", _ => op.ToString(),
    };

    public static CompareOp Parse(string text) => text.Trim().ToLowerInvariant() switch
    {
        "exists" or "has" or "set" => CompareOp.Exists,
        "missing" or "notset" or "none" => CompareOp.Missing,
        "==" or "=" or "eq" => CompareOp.Equal,
        "!=" or "<>" or "ne" => CompareOp.NotEqual,
        "<" or "lt" => CompareOp.Less,
        "<=" or "le" => CompareOp.LessOrEqual,
        ">" or "gt" => CompareOp.Greater,
        ">=" or "ge" => CompareOp.GreaterOrEqual,
        _ => throw new FormatException(Tr($"Unknown operator '{text}' (allowed: exists, missing, ==, !=, <, <=, >, >=).")),
    };
}
