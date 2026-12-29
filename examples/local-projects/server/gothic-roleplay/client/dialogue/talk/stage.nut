// The whole screen of a conversation: subtitle, topics, keys and the mouse.
DialogueEndOption <- 255;

class DialogueStage extends UiElement {
    npc = -1;
    npcName = "";
    subtitle = null;
    choices = null;
    lines = null;
    lineUntil = 0;
    isWaiting = false;

    constructor(options = null) {
        interactive = true;
        focusable = true;
        wantsKeys = true;
        lines = [];
        base.constructor(options);
        subtitle = add(DialogueSubtitle({ visible = false }));
        choices = add(DialogueChoices({ visible = false, options = [] }));
    }

    function layout() {
        local margin = uiPx(24);
        local subtitleWidth = uiMin(uiPx(760), rw - 2 * margin);
        local choicesWidth = uiMin(uiPx(1100), rw - 2 * margin);

        placePart(subtitle, subtitleWidth, ry + margin, rh / 2 - margin);
        local height = uiMin(choices.prefH(choicesWidth), rh / 2 - margin);
        placePart(choices, choicesWidth, ry + rh - margin - height, height);
    }

    function placePart(part, width, y, limit) {
        if (!part.visible) {
            part.conceal();
            return;
        }

        part.place(rx + (rw - width) / 2, y, width, uiMin(part.prefH(width), limit));
    }

    function hear(message) {
        npc = message.npc;
        npcName = message.name;
        isWaiting = false;
        lines.clear();

        if (message.question != "") {
            lines.append({ id = heroId, speaker = getPlayerName(heroId), text = message.question });
        }

        if (message.answer != "") {
            lines.append({ id = npc, speaker = npcName, text = message.answer });
        }

        choices.set({ options = message.options, locked = message.locked, selected = 0, first = 0 });
        nextLine();
    }

    function isSpeaking() {
        return lineUntil > 0;
    }

    function nextLine() {
        if (lines.len() == 0) {
            lineUntil = 0;
            showChoices();
            return;
        }

        local line = lines[0];
        lines.remove(0);
        lineUntil = getTickCount() + 1400 + line.text.len() * 50;
        subtitle.set({ visible = true, speaker = line.speaker, text = line.text });
        choices.set({ visible = false });

        if (isPlayerStreamed(line.id) || line.id == heroId) {
            playGesticulation(line.id);
        }
    }

    function showChoices() {
        subtitle.set({ visible = false });
        choices.set({ visible = !isWaiting && choices.options.len() > 0 });
    }

    function answered() {
        isWaiting = false;
        showChoices();
    }

    function update(now) {
        if (isSpeaking() && now >= lineUntil) {
            nextLine();
        }
    }

    function choose(index) {
        if (isWaiting || isSpeaking() || index >= choices.options.len() || choices.isLocked(index)) {
            return;
        }

        isWaiting = true;
        showChoices();
        CSharpProtocol.send(DialogueChoiceMessage(index));
    }

    function hovered(px, py) {
        local index = choices.optionAt(px, py);
        if (index != null) {
            choices.select(index);
        }
    }

    function pressed(px, py) {
        if (isSpeaking()) {
            nextLine();
            return;
        }

        local index = choices.optionAt(px, py);
        if (index != null) {
            choose(index);
        }
    }

    function wheel(direction) {
        move(direction > 0 ? -1 : 1);
        return true;
    }

    function move(step) {
        local count = choices.options.len();
        if (!isSpeaking() && count > 0) {
            choices.select((choices.selected + step + count) % count);
        }
    }

    function key(code) {
        local confirms = code == KEY_RETURN || code == KEY_NUMPADENTER || code == KEY_SPACE;
        if (isSpeaking()) {
            if (confirms) {
                nextLine();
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
}

DialogueNumberKeys <- [KEY_1, KEY_2, KEY_3, KEY_4, KEY_5, KEY_6, KEY_7, KEY_8, KEY_9];
