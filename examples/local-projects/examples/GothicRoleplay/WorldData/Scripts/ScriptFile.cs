namespace GothicRoleplay.WorldData;

/// <summary>
/// Compiled Daedalus scripts (GOTHIC.DAT). The code is read in order, without running conditions, which is enough for
/// startup functions, routines and bodies of characters.
/// </summary>
internal sealed partial class ScriptFile
{
    private const int TypeFloat = 1, TypeInteger = 2, TypeText = 3, TypeClass = 4, TypeFunction = 5, TypePrototype = 6, TypeInstance = 7;
    private const int FlagClassMember = 4;

    private const byte Return = 60, Call = 61, CallExternal = 62;
    private const byte PushInteger = 64, PushVariable = 65, PushInstance = 67;
    private const byte AssignFirst = 9, AssignText = 70, AssignTextReference = 71, AssignFunction = 72, AssignFloat = 73, AssignInstance = 74;
    private const byte Jump = 75, JumpIfZero = 76, SetInstance = 80, PushVariableAt = 245;

    private sealed record Symbol(int Index, string Name, int Type, int Flags, int Count, object?[] Values, int Address, int Parent);

    private readonly byte[] data;
    private readonly List<Symbol> symbols = [];
    private readonly Dictionary<string, Symbol> byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, Symbol> functions = [];
    private int at;
    private int code;

    public ScriptFile(byte[] data)
    {
        this.data = data;
        ReadSymbols();
    }

    public IEnumerable<string> Functions =>
        symbols.Where(symbol => symbol.Type == TypeFunction && symbol.Address >= 0).Select(symbol => symbol.Name);

    public IEnumerable<string> Instances =>
        symbols.Where(symbol => symbol.Type == TypeInstance && symbol.Address >= 0).Select(symbol => symbol.Name);

    public bool Has(string name) => byName.ContainsKey(name);

    public string? NameOf(int symbol) => symbol >= 0 && symbol < symbols.Count ? symbols[symbol].Name : null;

    public int? Integer(string name) => byName.TryGetValue(name, out Symbol? symbol) && symbol.Values is [int value, ..] ? value : null;

    /// <summary>Calls in the body of a function, in the order of the file (from both branches of every condition).</summary>
    public IReadOnlyList<ScriptCall> CallsIn(string function)
    {
        var calls = new List<ScriptCall>();
        Walk(function, calls, []);
        return calls;
    }

    public IReadOnlyList<ScriptAssignment> AssignmentsIn(string instance)
    {
        var assignments = new List<ScriptAssignment>();
        Symbol? symbol = byName.GetValueOrDefault(instance);
        if (symbol is { Parent: >= 0 } && symbols[symbol.Parent].Type == TypePrototype)
        {
            Walk(symbols[symbol.Parent].Name, [], assignments);
        }

        Walk(instance, [], assignments);
        return assignments;
    }

    private void Walk(string name, List<ScriptCall> calls, List<ScriptAssignment> assignments)
    {
        if (!byName.TryGetValue(name, out Symbol? start) || start.Address < 0)
        {
            return;
        }

        var stack = new List<(object? Value, Symbol? Source, int Index)>();
        at = code + start.Address;
        int furthest = at;
        int block = 0;

        while (at < data.Length)
        {
            byte operation = data[at++];
            switch (operation)
            {
                case Return:
                    if (at > furthest)
                    {
                        return;
                    }

                    stack.Clear();
                    break;

                case Call:
                    Collect(functions.GetValueOrDefault(ReadInteger()), stack, calls, block);
                    break;

                case CallExternal:
                    Collect(symbols[ReadInteger()], stack, calls, block);
                    break;

                case PushInteger:
                    stack.Add((ReadInteger(), null, 0));
                    break;

                case PushVariable:
                    Push(stack, symbols[ReadInteger()], 0);
                    break;

                case PushInstance:
                    Symbol pushed = symbols[ReadInteger()];
                    stack.Add((pushed.Name, pushed, 0));
                    break;

                case PushVariableAt:
                    Symbol array = symbols[ReadInteger()];
                    Push(stack, array, data[at++]);
                    break;

                case AssignFirst or AssignText or AssignTextReference or AssignFunction or AssignFloat or AssignInstance:
                    if (stack.Count >= 2 && stack[^1].Source is { } target)
                    {
                        assignments.Add(new ScriptAssignment(target.Name, stack[^1].Index, stack[^2].Value, stack[^2].Source?.Name, stack[^2].Index));
                    }

                    stack.Clear();
                    break;

                case Jump or JumpIfZero:
                    block += operation == JumpIfZero ? 1 : 0;
                    furthest = Math.Max(furthest, code + ReadInteger());
                    stack.Clear();
                    break;

                case SetInstance:
                    at += 4;
                    break;

                default:
                    Combine(operation, stack);
                    break;
            }
        }
    }

    private static void Push(List<(object?, Symbol?, int)> stack, Symbol symbol, int index)
    {
        object? value = index < symbol.Values.Length ? symbol.Values[index] : null;
        stack.Add((value, symbol, index));
    }

    private static void Collect(Symbol? function, List<(object? Value, Symbol? Source, int Index)> stack, List<ScriptCall> calls, int block)
    {
        if (function is null)
        {
            stack.Clear();
            return;
        }

        int count = Math.Min(function.Count, stack.Count);
        calls.Add(new ScriptCall(function.Name, [.. stack.Skip(stack.Count - count).Select(entry => entry.Value)], block));
        stack.Clear();
    }

    private static void Combine(byte operation, List<(object? Value, Symbol?, int)> stack)
    {
        const byte Minus = 30, Plus = 31, Not = 32, Negate = 33;
        if (operation is Minus or Plus or Not or Negate || stack.Count < 2)
        {
            return;
        }

        object? result = (operation, stack[^1].Value, stack[^2].Value) switch
        {
            (0, int left, int right) => left + right,
            (1, int left, int right) => left - right,
            (2, int left, int right) => left * right,
            (6, int left, int right) => left | right,
            _ => null,
        };

        stack.RemoveRange(stack.Count - 2, 2);
        stack.Add((result, null, 0));
    }
}
