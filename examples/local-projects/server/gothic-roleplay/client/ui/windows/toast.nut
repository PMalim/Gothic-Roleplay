// A short message that disappears.
class UiToast extends UiTip {
    until = 0;
    color = null;

    function layoutAt(top) {
        lines = uiWrap(text, UiTheme.font, uiMin(uiPx(300), Ui.width - uiPx(70)));
        local height = lines.len() * uiPx(UiTheme.lineHeight) + uiPx(16);
        local width = uiMin(uiPx(330), Ui.width - uiPx(40));
        place(Ui.width - width - uiPx(20), top, width, height);
        return top + height + uiPx(8);
    }

    function build() {
        back = frame();
    }

    function paint() {
        while (_views.len() < lines.len() + 1) {
            glyphs(UiTheme.font);
        }

        back.draw(rx, ry, rw, rh, UiTheme.line);
        foreach (i, view in _views) {
            if (i > 0) {
                if (i <= lines.len()) {
                    view.draw(
                        rx + uiPx(14),
                        ry + uiPx(8) + (i - 1) * uiPx(UiTheme.lineHeight),
                        lines[i - 1],
                        color != null ? color : UiTheme.text
                    );
                } else {
                    view.hide();
                }
            }
        }
    }
}

function uiToastUpdate(now) {
    if (Ui.toasts.len() == 0) {
        return;
    }

    for (local i = Ui.toasts.len() - 1; i >= 0; i--) {
        if (now >= Ui.toasts[i].until) {
            local old = Ui.toasts[i];
            Ui.toasts.remove(i);
            old.destroy();
        }
    }

    local top = uiPx(90);
    foreach (toast in Ui.toasts) {
        top = toast.layoutAt(top);
    }
}

function Ui::toast(text, millis = 4000, color = null) {
    if (toasts.len() >= 5) {
        local old = toasts[0];
        toasts.remove(0);
        old.destroy();
    }

    local toast = UiToast({ text = text, color = color, until = getTickCount() + millis });
    toasts.append(toast);
    return toast;
}
