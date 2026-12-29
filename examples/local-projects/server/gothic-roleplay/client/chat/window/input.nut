// The field for typing, with the history and switching of modes.
class ChatInput extends UiInput {
    view = null;

    constructor(options = null) {
        base.constructor(options);
        wantsKeys = true;
    }

    function focused(on) {
        base.focused(on);
        anchor = caret;
        repaint();
    }

    function escape() {
        view.stop();
        return true;
    }

    function moveTo(position, extend) {
        base.moveTo(position, extend);
        if (anchor != caret) {
            view.log.deselect();
        }
    }

    function pressed(px, py) {
        view.log.deselect();
        base.pressed(px, py);
    }

    function clearSelection() {
        anchor = caret;
        repaint();
    }

    function shortcut(code) {
        if (code == KEY_C && view.log.selection() != "") {
            setClipboardText(view.log.selection());
            return true;
        }

        if (code == KEY_A) {
            if (text == "") {
                view.log.selectAll();
                return true;
            }

            view.log.deselect();
        }

        if (code == KEY_C && selection() == "" && text != "") {
            setClipboardText(text);
            return true;
        }

        return false;
    }

    function turnPage(step) {
        if (Ui.shift()) {
            view.log.scrollBy(step * view.log.page());
        } else {
            view.cycleChannel(step);
        }
    }

    function key(code) {
        if (Ui.ctrl() && !isKeyPressed(KEY_RMENU) && shortcut(code)) {
            return true;
        }

        switch (code) {
            case KEY_TAB:
                view.cycleMode(Ui.shift() ? -1 : 1);
                return true;

            case KEY_UP:
                setText(chatHistoryStep(1, text));
                return true;

            case KEY_DOWN:
                setText(chatHistoryStep(-1, text));
                return true;

            case KEY_PRIOR:
                turnPage(-1);
                return true;

            case KEY_NEXT:
                turnPage(1);
                return true;
        }

        return base.key(code);
    }
}
