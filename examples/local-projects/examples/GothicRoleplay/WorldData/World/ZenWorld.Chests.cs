using System.Text;

namespace GothicRoleplay.WorldData;

/// <summary>Chests of the world with their locks and contents.</summary>
internal sealed partial class ZenWorld
{
    /// <summary>The lock of a chest that only a key opens in the game.</summary>
    private const int PinsOfKey = 6;

    // Texts of a chest after its model, in the order of the file.
    private const int KeyText = 8;
    private const int LockText = 9;
    private const int ContentsText = 10;

    public List<WorldChest> Chests { get; } = [];

    private void ReadChests()
    {
        byte[] opening = Encoding.Latin1.GetBytes(" oCMobContainer:oCMobInter:oCMOB:zCVob ");
        for (int found = Find(opening, 0); found >= 0; found = Find(opening, found + opening.Length))
        {
            at = found;
            while (data[at] != ']')
            {
                at++;
            }

            at++;
            if (ReadChest() is { } chest)
            {
                Chests.Add(chest);
            }
        }
    }

    private WorldChest? ReadChest()
    {
        float[]? position = null;
        string model = "";
        var texts = new List<string>();
        int depth = 0;
        while (depth >= 0 && at < data.Length)
        {
            (byte type, ReadOnlyMemory<byte> value) = Next();
            if (type == Raw && value.Length >= SpotRotationOffset)
            {
                position ??= AsVector(value[SpotPositionOffset..]);
                continue;
            }

            if (type != Text)
            {
                continue;
            }

            // Objects inside, e.g. the model and the behaviour, open with their name and close with "[]".
            string text = AsText(value).Trim().ToUpperInvariant();
            if (text.StartsWith('['))
            {
                depth += text == "[]" ? -1 : 1;
            }
            else if (depth == 0 && model.Length > 0)
            {
                texts.Add(text);
            }
            else if (depth == 0 && position is not null && Path.GetExtension(text) is ".MDS" or ".ASC" or ".3DS" or ".MDL")
            {
                model = text;
            }
        }

        return position is null || model.Length == 0 || texts.Count <= ContentsText ? null : new WorldChest
        {
            Model = model,
            X = MathF.Round(position[0]),
            Y = MathF.Round(position[1]),
            Z = MathF.Round(position[2]),
            Pins = texts[LockText].Length == 0 && texts[KeyText].Length > 0 ? PinsOfKey : Math.Min(texts[LockText].Length, Life.Treasure.MostPins),
            Items = ChestContents.Read(texts[ContentsText]),
        };
    }
}
