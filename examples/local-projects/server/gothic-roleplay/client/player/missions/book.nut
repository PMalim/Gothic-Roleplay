// Missions of the player as the server described them.
Missions <- {
    list = [],
    loaded = false,
};

function missionGoals(text) {
    local goals = [];
    if (text == "") {
        return goals;
    }

    foreach (line in split(text, "\n")) {
        local parts = split(line, "|");
        if (parts.len() == 4) {
            goals.append({
                instance = parts[0],
                title = parts[1],
                have = parts[2].tointeger(),
                need = parts[3].tointeger(),
            });
        }
    }

    return goals;
}

function missionsRead(message) {
    local list = [];
    foreach (i, id in message.ids) {
        list.append({
            id = id,
            title = message.titles[i],
            giver = message.givers[i],
            text = message.texts[i],
            goals = missionGoals(message.goals[i]),
            reward = message.rewards[i],
            done = message.done[i],
        });
    }

    return list;
}

function missionsOf(done) {
    return Missions.list.filter(@(i, mission) mission.done == done);
}

function missionFind(id) {
    foreach (mission in Missions.list) {
        if (mission.id == id) {
            return mission;
        }
    }

    return null;
}
