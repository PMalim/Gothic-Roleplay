using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Places used with the left Ctrl: a stump, a chest, a notice board. The arrays have the same length, distances are in cm.
/// Models: placed there by the client; empty: the world already has something.
/// </summary>
[Message(67)]
public sealed record PlacesMessage(string[] Ids, string[] Hints, int[] X, int[] Y, int[] Z, int[] Angles, int[] Reach, string[] Models);

/// <summary>Client → server: the player uses a place.</summary>
[Message(68)]
public sealed record PlaceUseMessage(string Id);

/// <summary>
/// A window described by the server: a text, rows with buttons, fields to fill and buttons below. Buttons are lines
/// "action|caption", fields are lines "caption|longest text". An empty Title closes the window.
/// </summary>
[Message(69)]
public sealed record LifeWindowMessage(
    string Window,
    string Title,
    string Text,
    string[] Keys,
    string[] Names,
    string[] Notes,
    string[] Items,
    int[] Amounts,
    string[] RowButtons,
    string[] Fields,
    string[] Buttons);

/// <summary>Client → server: a button of such a window. Key: the row, empty for the buttons below.</summary>
[Message(70)]
public sealed record LifeActionMessage(string Window, string Action, string Key, string[] Values);

/// <summary>Everyday life of the player. ExperienceFrom and ExperienceTo are the limits of the present level.</summary>
[Message(71)]
public sealed record LifeMessage(
    short Level,
    int Experience,
    int ExperienceFrom,
    int ExperienceTo,
    int Points,
    byte Food,
    bool IsWellFed,
    bool IsHungry,
    short Wound,
    short Fever,
    int Fine,
    int Wage,
    string Horse,
    string Company,
    bool IsChilled,
    bool IsTired,
    string Faith,
    bool IsOnDuty);

/// <summary>Client → server: show the window of the own brotherhood.</summary>
[Message(72)]
public sealed record CompanyRequestMessage();

/// <summary>Client → server: help for an unconscious player, and in the guard a fine.</summary>
[Message(73)]
public sealed record MeetRequestMessage(int Player);
