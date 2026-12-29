using GothicRoleplay.Building;

namespace GothicRoleplay;

/// <summary>Objects added to the world with the F4 editor (docs/budowanie.md).</summary>
public sealed partial class Gamemode
{
    private BuiltWorld built = null!;

    private void StartBuilding()
    {
        server.Network.Register<BuiltMessage>();
        built = new BuiltWorld(server, director);
        editor?.Use(built);
    }
}
