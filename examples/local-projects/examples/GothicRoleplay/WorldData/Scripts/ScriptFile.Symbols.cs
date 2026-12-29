using System.Buffers.Binary;
using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>Reading the symbol table.</summary>
internal sealed partial class ScriptFile
{
    private void ReadSymbols()
    {
        at = 1;
        int count = ReadInteger();
        at += count * 4;

        for (int index = 0; index < count; index++)
        {
            Symbol symbol = ReadSymbol(index);
            symbols.Add(symbol);
            if (symbol.Name.Length > 0)
            {
                byName[symbol.Name] = symbol;
            }

            if (symbol.Type is TypeFunction && symbol.Address >= 0)
            {
                functions[symbol.Address] = symbol;
            }
        }

        at += 4;
        code = at;
    }

    private Symbol ReadSymbol(int index)
    {
        string name = ReadInteger() != 0 ? ReadLine() : "";
        at += 4;
        int properties = ReadInteger();
        at += 5 * 4;

        int count = properties & 0xFFF;
        int type = (properties >> 12) & 0xF;
        int flags = (properties >> 16) & 0x3F;
        object?[] values = [];
        int address = -1;

        if ((flags & FlagClassMember) == 0)
        {
            switch (type)
            {
                case TypeFloat:
                    values = [.. Enumerable.Range(0, count).Select(_ => (object?)BitConverter.Int32BitsToSingle(ReadInteger()))];
                    break;

                case TypeInteger:
                    values = [.. Enumerable.Range(0, count).Select(_ => (object?)ReadInteger())];
                    break;

                case TypeText:
                    values = [.. Enumerable.Range(0, count).Select(_ => (object?)ReadLine())];
                    break;

                case TypeClass:
                    at += 4;
                    break;

                case TypeFunction or TypePrototype or TypeInstance:
                    address = ReadInteger();
                    break;
            }
        }

        int parent = ReadInteger();
        return new Symbol(index, name, type, flags, count, values, address, parent);
    }

    private int ReadInteger()
    {
        int value = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at));
        at += 4;
        return value;
    }

    private string ReadLine()
    {
        int end = data.AsSpan(at).IndexOf((byte)'\n');
        string line = Encoding.Latin1.GetString(data, at, end);
        at += end + 1;
        return line;
    }
}
