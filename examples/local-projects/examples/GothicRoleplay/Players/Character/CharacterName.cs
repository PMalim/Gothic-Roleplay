using System.Text.RegularExpressions;

namespace GothicRoleplay.Players;

/// <summary>Rules for names of characters. G2O takes at most 18 characters.</summary>
public static partial class CharacterName
{
    public const int Shortest = 3;
    public const int Longest = 18;

    /// <summary>Null when the name is fine.</summary>
    public static string? ProblemWith(string name) => name.Length switch
    {
        < Shortest => Tr($"The name must have at least {Shortest} letters."),
        > Longest => Tr($"The name can have at most {Longest} characters."),
        _ => Pattern().IsMatch(name) ? null : Tr("The name can only have letters, with a single space, hyphen or apostrophe between them."),
    };

    [GeneratedRegex("^[A-Za-zĄĆĘŁŃÓŚŹŻąćęłńóśźż]+([ '-][A-Za-zĄĆĘŁŃÓŚŹŻąćęłńóśźż]+)*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
