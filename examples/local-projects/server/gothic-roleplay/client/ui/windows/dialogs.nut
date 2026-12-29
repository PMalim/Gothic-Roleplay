// Ready windows: a message, a question, typing and a menu.
function Ui::dialog(title, text, buttons, content = null) {
    local window = UiWindow({ title = title, modal = true, w = 420 });
    if (text != "") {
        window.add(UiText({ text = text, wrap = true }));
    }

    if (content != null) {
        window.add(content);
    }

    local row = window.add(UiRow());
    row.add(UiSpacer());

    foreach (item in buttons) {
        local run = "onClick" in item ? item.onClick : null;

        row.add(UiButton({
            text = item.text,
            primary = "primary" in item && item.primary,
            w = 110,
            onClick = function(button) {
                if (run != null) {
                    run();
                }

                window.close();
            },
        }));
    }

    window.show();
    return window;
}

function Ui::alert(title, text, onOk = null) {
    return dialog(title, text, [{ text = "OK", primary = true, onClick = onOk }]);
}

function Ui::confirm(title, text, onYes, onNo = null) {
    return dialog(title, text, [
        { text = tr("Yes"), primary = true, onClick = onYes },
        { text = tr("No"), onClick = onNo },
    ]);
}

function Ui::prompt(title, text, onOk, options = null) {
    local input = UiInput(options);

    local window = dialog(
        title,
        text,
        [
            {
                text = "OK",
                primary = true,
                onClick = function() {
                    onOk(input.text);
                },
            },
            { text = tr("Cancel") },
        ],
        input
    );

    Ui.flush();
    Ui.setFocus(input);
    return window;
}

function Ui::menu(items, onPick, width = 200) {
    if (!capturing) {
        return;
    }

    openPopup(null, UiPopupList({
        items = items,
        rows = uiMin(10, items.len()),
        menuW = width,
        atX = mouseX,
        atY = mouseY,
        onPick = function(index) {
            Ui.closePopup();
            onPick(index);
        },
    }));
}
