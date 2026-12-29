namespace GothicRoleplay.Editor;

/// <summary>
/// Kind of a field in the node editor (CEF): decides about the control and how its text becomes a JSON value. Every field
/// also takes a "$parameter" (a value from the behaviours of the character or from the "with" of a subtree).
/// </summary>
public enum ParamKind
{
    Number, Int, Bool, Text, Enum, Value,
    /// <summary>A target: the blackboard key of a character, here, home, global:alarm, at:id.</summary>
    Target,
    /// <summary>A number or [min, max] ("2-5").</summary>
    Range,
    /// <summary>A text or a list of texts (one line = one element).</summary>
    Lines,
    Anim, Anims, Key, Tree, Need, PlaceKind, PlaceId,
    /// <summary>An object with parameters of a subtree: lines "name = value".</summary>
    With,
    /// <summary>A list of utility scores: lines "need:hunger" or "need:fatigue logistic threshold=0.6 slope=10".</summary>
    Considerations,
    Numbers,
    /// <summary>Any JSON (e.g. the condition node of a guard).</summary>
    Json,
}

/// <summary>A field of a node in the editor: name in JSON, kind, default value (description), hint and allowed values.</summary>
public sealed record ParamSpec(string Name, ParamKind Kind, string? Default = null, string Hint = "", bool Required = false, string[]? Options = null);
