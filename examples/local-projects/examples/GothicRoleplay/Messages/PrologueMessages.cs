using GothicOnline.Network;

namespace GothicRoleplay;

/// <summary>
/// Server → client: play the prologue. It carries the whole conversation, so the client plays it alone. The three arrays of
/// homes have the same length, and so have those of callings; Notes: what the answer gives, lines separated by '\n'.
/// </summary>
[Message(61)]
public sealed record PrologueMessage(
    string Captain,
    string[] Greeting,
    string AskHome,
    string[] HomeAnswers,
    string[] HomeReplies,
    string[] HomeNotes,
    string AskCalling,
    string[] CallingAnswers,
    string[] CallingReplies,
    string[] CallingNotes,
    string[] Farewell);

/// <summary>Client → server: the prologue is over; places of the chosen answers in the arrays of <see cref="PrologueMessage"/>.</summary>
[Message(62)]
public sealed record PrologueDoneMessage(byte Home, byte Calling);
