// Finds an unconscious player next to the hero, to heal them with Ctrl.
RescueReach <- 250.0;

function rescueDistance(person) {
    local distance = playersHero().distanceTo(person);
    return distance != null ? distance : RescueReach + 1.0;
}

// The one the hero looks at, or else the nearest one lying within reach.
function rescueTarget() {
    local focused = playerFocused();
    if (focused != null) {
        return focused.dead() && rescueDistance(focused) <= RescueReach ? focused : null;
    }

    if (npcFocused()) {
        return null;
    }

    local nearest = null;
    local best = RescueReach;
    foreach (person in playersNear()) {
        local distance = person.dead() ? rescueDistance(person) : RescueReach + 1.0;
        if (distance <= best) {
            nearest = person;
            best = distance;
        }
    }

    return nearest;
}

// The server answers with the window of healing items.
function rescueStart() {
    local person = rescueTarget();
    if (person == null) {
        return false;
    }

    CSharpProtocol.send(MeetRequestMessage(person.id));
    return true;
}
