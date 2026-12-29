// What the server says about missions.
CSharpProtocol.on(MissionsMessage, function(message) {
    Missions.list = missionsRead(message);
    Missions.loaded = true;

    local window = Ui.opened("player.missions");
    if (window != null) {
        window.tag.refresh();
    }
});

CSharpProtocol.on(MissionProgressMessage, function(message) {
    missionProgressShow(message);
});
