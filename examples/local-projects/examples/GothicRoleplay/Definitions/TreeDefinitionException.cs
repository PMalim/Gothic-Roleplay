namespace GothicRoleplay.Definitions;

/// <summary>An error in a tree definition: the path to the node in the JSON file and a description.</summary>
public sealed class TreeDefinitionException(string path, string message, Exception? inner = null)
    : Exception($"{path}: {message}", inner)
{
    public string NodePath { get; } = path;

    /// <summary>A $parameter has no value here. It is fine for a tree other trees use: they give the value.</summary>
    public bool IsMissingParameter { get; init; }
}
