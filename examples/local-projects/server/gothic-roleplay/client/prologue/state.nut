// The first scene of a new character, played by this client alone (docs/prolog.md). The server only starts it and waits
// for the two answers.
Prologue <- {
    active = false,
    message = null,
    cast = null,
    story = null,
    talk = null,
    checkedAt = 0,
};

PrologueHour <- 19;
PrologueMinute <- 40;

function prologueIsOn() {
    return Prologue.active;
}

// The light of the evening stays, whatever the hour on the server is.
function prologueDaylight(now) {
    if (now < Prologue.checkedAt) {
        return;
    }

    Prologue.checkedAt = now + 1000;
    local clock = getTime();
    if (clock.hour != PrologueHour || clock.min < PrologueMinute - 5 || clock.min > PrologueMinute + 5) {
        setTime(PrologueHour, PrologueMinute, clock.day);
    }
}
