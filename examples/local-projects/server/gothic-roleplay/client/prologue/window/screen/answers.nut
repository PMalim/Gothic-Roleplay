// Answers of the player and skipping the scene.
function PrologueScreen::ask(options, gains) {
    notes = gains;
    choices.set({ visible = true, options = options, selected = 0, first = 0 });
    describe();
}

function PrologueScreen::answered() {
    choices.set({ visible = false });
    note.set({ visible = false });
}

function PrologueScreen::describe() {
    local text = choices.selected < notes.len() ? notes[choices.selected] : "";
    note.set({ visible = text != "", text = text });
}

function PrologueScreen::hovered(px, py) {
    local index = choices.visible ? choices.optionAt(px, py) : null;
    if (index != null && index != choices.selected) {
        choices.select(index);
        describe();
    }
}

function PrologueScreen::pressed(px, py) {
    if (!choices.visible) {
        skip();
        return;
    }

    local index = choices.optionAt(px, py);
    if (index != null) {
        choose(index);
    }
}

function PrologueScreen::wheel(direction) {
    move(direction > 0 ? -1 : 1);
    return true;
}

function PrologueScreen::move(step) {
    local count = choices.options.len();
    if (choices.visible && count > 0) {
        choices.select((choices.selected + step + count) % count);
        describe();
    }
}

function PrologueScreen::choose(index) {
    if (index < choices.options.len() && onChoose != null) {
        onChoose(index);
    }
}

function PrologueScreen::skip() {
    if (onSkip != null) {
        onSkip();
    }
}

function PrologueScreen::key(code) {
    local confirms = code == KEY_RETURN || code == KEY_NUMPADENTER || code == KEY_SPACE;
    if (!choices.visible) {
        if (confirms) {
            skip();
        }

        return true;
    }

    if (confirms) {
        choose(choices.selected);
    } else if (code == KEY_UP) {
        move(-1);
    } else if (code == KEY_DOWN) {
        move(1);
    } else {
        local index = DialogueNumberKeys.find(code);
        if (index != null) {
            choose(index);
        }
    }

    return true;
}
