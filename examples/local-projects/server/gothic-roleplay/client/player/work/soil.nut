// What the server says about the field the player works on.
FieldSoil <- {
    title = "",
    soil = 0,
    growth = 100,
    roundFrom = 0,
    round = 0,
    working = false,
    // The player has moved, and the server has not confirmed the end yet.
    leaving = false,
    endedAt = 0,
    // The result stays on the screen for a moment after the work.
    stay = 4000,
};

FieldSoilStates <- [
    { from = 80, title = tr("Excellent soil") },
    { from = 60, title = tr("Good soil") },
    { from = 40, title = tr("Ordinary soil") },
    { from = 20, title = tr("Poor soil") },
    { from = 0, title = tr("Barren soil") },
];

function fieldSoilState(soil) {
    foreach (state in FieldSoilStates) {
        if (soil >= state.from) {
            return state;
        }
    }

    return FieldSoilStates[FieldSoilStates.len() - 1];
}

function fieldSoilGrowth(growth) {
    if (growth == 100) {
        return tr("Crops grow at the usual pace");
    }

    local change = growth - 100;
    return tr("Crops grow") + " " + (change > 0 ? "+" : "") + change + "%";
}
