// Keys of a field.
function UiInput::character(code) {
    if (isEnabled()) {
        insert(code.tochar());
    }
}

function UiInput::key(code) {
    local extend = Ui.shift();
    local ctrl = Ui.ctrl();

    if (ctrl && !isKeyPressed(KEY_RMENU)) {
        if (code == KEY_A) {
            anchor = 0;
            caret = text.len();
            awake();
            repaint();
            return true;
        }

        if ((code == KEY_C || code == KEY_X) && selection() != "" && !password) {
            setClipboardText(selection());
            if (code == KEY_X) {
                insert("");
            }

            return true;
        }
    }

    switch (code) {
        case KEY_LEFT:
            if (!extend && anchor != caret && !ctrl) {
                moveTo(uiMin(anchor, caret), false);
            } else {
                moveTo(ctrl ? wordFrom(caret, -1) : caret - 1, extend);
            }

            return true;

        case KEY_RIGHT:
            if (!extend && anchor != caret && !ctrl) {
                moveTo(uiMax(anchor, caret), false);
            } else {
                moveTo(ctrl ? wordFrom(caret, 1) : caret + 1, extend);
            }

            return true;

        case KEY_HOME:
            moveTo(0, extend);
            return true;

        case KEY_END:
            moveTo(text.len(), extend);
            return true;

        case KEY_BACK:
        case KEY_DELETE:
            if (anchor == caret) {
                local to = code == KEY_BACK
                    ? (ctrl ? wordFrom(caret, -1) : caret - 1)
                    : (ctrl ? wordFrom(caret, 1) : caret + 1);

                anchor = uiClamp(to, 0, text.len());
            }

            local start = uiMin(anchor, caret);
            local stop = uiMax(anchor, caret);
            change(text.slice(0, start) + text.slice(stop), start);
            return true;

        case KEY_RETURN:
        case KEY_NUMPADENTER:
            if (onSubmit != null) {
                local handler = onSubmit;
                handler(this, text);
                return true;
            }

            local window = root();
            local button = window instanceof UiWindow ? window.primaryButton() : null;

            if (button != null) {
                button.click();
            }

            return true;
    }

    return false;
}
