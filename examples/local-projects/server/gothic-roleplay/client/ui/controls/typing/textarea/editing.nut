// Changing the text and moving the caret between lines.
function UiTextArea::change(value, position) {
    caret = anchor = position;
    base.change(value, position);
    follow();
    repaint();
}

function UiTextArea::moveTo(position, extend) {
    base.moveTo(position, extend);
    follow();
    repaint();
}

function UiTextArea::paste(value) {
    if (!isEnabled()) {
        return;
    }

    local clean = "";
    local free = maxLength - text.len() + selection().len();

    foreach (char in value) {
        local code = char & 0xFF;
        if (code >= 32 || code == '\n') {
            clean += code.tochar();
        } else if (code == '\t') {
            clean += " ";
        }
    }

    if (clean.len() > free) {
        clean = clean.slice(0, uiMax(0, free));
    }

    if (clean != "") {
        insert(clean);
    }
}

function UiTextArea::rowStep(code) {
    switch (code) {
        case KEY_UP:
            return -1;

        case KEY_DOWN:
            return 1;

        case KEY_PRIOR:
            return -page();
    }

    return page();
}

function UiTextArea::key(code) {
    local all = segments();
    local row = rowOf(caret);
    local extend = Ui.shift();

    switch (code) {
        case KEY_UP:
        case KEY_DOWN:
        case KEY_PRIOR:
        case KEY_NEXT:
            local to = row + rowStep(code);
            if (to < 0) {
                moveTo(0, extend);
            } else if (to >= all.len()) {
                moveTo(text.len(), extend);
            } else {
                moveTo(nearest(all[to], widthOf(text, all[row].from, caret)), extend);
            }

            return true;

        case KEY_HOME:
            moveTo(Ui.ctrl() ? 0 : all[row].from, extend);
            return true;

        case KEY_END:
            moveTo(Ui.ctrl() ? text.len() : nearest(all[row], 1000000), extend);
            return true;

        case KEY_RETURN:
        case KEY_NUMPADENTER:
            if (onSubmit != null && Ui.ctrl()) {
                local handler = onSubmit;
                handler(this, text);
            } else if (isEnabled()) {
                insert("\n");
            }

            return true;
    }

    return base.key(code);
}
