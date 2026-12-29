// Starts the C# gamemode.
// The whole NPC simulation lives in GothicRoleplay.dll (examples/GothicRoleplay): behaviour tree engine, generator, agents.
// hotReload = true: a rebuilt GothicRoleplay.dll (Debug build or the deploy script) is reloaded without restarting the server.
// The JSON in gamemodes/GothicRoleplay/behaviors is watched by the gamemode itself (edit a tree -> the village rebuilds its trees).
csharpStart("gamemodes/GothicRoleplay/GothicRoleplay.dll", "GothicRoleplay.Gamemode", 1250, true);

addEventHandler("onExit", function() {
    csharpStop();
}, 2147483647);
