using System.Text;

namespace GothicRoleplay.Agents;

/// <summary>Questions about the world for tree nodes.</summary>
public sealed partial class AgentDirector
{
    public NpcAgent? AgentOf(Character? character) => character is Npc npc ? byNpc.GetValueOrDefault(npc) : null;

    /// <summary>Position of a character from the last snapshot (NPCs of agents and players); others are read directly.</summary>
    public Position? PositionOf(Character? character)
    {
        if (character is not { IsValid: true }) return null;
        if (character is Npc npc && byNpc.TryGetValue(npc, out NpcAgent? agent)) return agent.IsAlive ? agent.Position : null;
        if (character is Player player && observers.TryGetValue(player.Id, out Observer? observer)) return observer.Alive ? observer.Position : null;
        try { return character.Position; }
        catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { return null; }
    }

    public bool IsAlive(Character? character)
    {
        if (character is not { IsValid: true }) return false;
        if (character is Npc npc && byNpc.TryGetValue(npc, out NpcAgent? agent)) return agent.IsAlive;
        if (character is Player player && observers.TryGetValue(player.Id, out Observer? observer)) return observer.Alive;
        try { return !character.IsDead; } catch (Exception error) when (error is ObjectDisposedException or GothicApiException) { return false; }
    }

    /// <summary>A body other than a human one, so perhaps a big one.</summary>
    public bool IsBeast(Character? character)
    {
        try
        {
            return character switch
            {
                Player player => IsBeast(player.Instance),
                Npc npc when byNpc.TryGetValue(npc, out NpcAgent? agent) => IsBeast(agent.Spec.Instance),
                _ => false,
            };
        }
        catch (Exception error) when (error is ObjectDisposedException or GothicApiException)
        {
            return false;
        }
    }

    private bool IsBeast(NpcInstance instance) => instance != NpcInstance.Hero && HumanLook(instance) is null;

    public TimeSpan TravelTime(float centimeters, bool walk) =>
        TimeSpan.FromSeconds(centimeters / SpeedOf(walk));

    /// <summary>Centimetres per second.</summary>
    public float SpeedOf(bool walk) => (float)Math.Max(10, walk ? Content.Settings.WalkSpeed : Content.Settings.RunSpeed);

    private static string SafeName(Player player)
    {
        try { return player.Name; } catch (Exception e) when (e is ObjectDisposedException or GothicApiException) { return Tr("player"); }
    }

    /// <summary>Text for the font of the game: Polish letters without their marks, typography as ASCII.</summary>
    public static string Ascii(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (char ch in text)
        {
            result.Append(ch switch
            {
                'ą' => 'a', 'ć' => 'c', 'ę' => 'e', 'ł' => 'l', 'ń' => 'n', 'ó' => 'o', 'ś' => 's', 'ź' => 'z', 'ż' => 'z',
                'Ą' => 'A', 'Ć' => 'C', 'Ę' => 'E', 'Ł' => 'L', 'Ń' => 'N', 'Ó' => 'O', 'Ś' => 'S', 'Ź' => 'Z', 'Ż' => 'Z',
                '›' => '>', '—' or '–' => '-', '„' or '”' or '“' => '"', '…' => '.', '·' => '*',
                < (char)128 => ch,
                _ => '?',
            });
        }
        return result.ToString();
    }
}
