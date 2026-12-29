// Draws the frame, the title and the darkness under a modal window.
function UiWindow::build() {
    if (modal) {
        veil = box(UiTheme.texFill);
    }

    back = frame();
    bar = field();
    caption = glyphs(UiTheme.font);
    cross = glyphs(UiTheme.font);
    grip = box(UiTheme.texFill);
}

function UiWindow::paint() {
    if (veil != null) {
        veil.draw(0, 0, Ui.width, Ui.height, UiTheme.dim);
    }

    if (frameless) {
        return;
    }

    back.draw(rx, ry, rw, rh, UiTheme.window);
    local head = titlePx();

    if (head == 0) {
        bar.hide();
        caption.hide();
        cross.hide();
    } else {
        bar.draw(rx, ry, rw, head, UiTheme.window);
        local ty = ry + (head - uiPx(18)) / 2;

        caption.draw(
            rx + uiPx(12),
            ty,
            uiEllipsis(title, UiTheme.font, rw - uiPx(24) - (closable ? head : 0)),
            UiTheme.title
        );

        if (closable) {
            cross.draw(
                rx + rw - head + (head - uiTextWidth("X", UiTheme.font)) / 2,
                ty,
                "X",
                Ui.hover == this && zone(Ui.mouseX, Ui.mouseY) == "close"
                    ? UiTheme.fieldHover
                    : UiTheme.accent
            );
        } else {
            cross.hide();
        }
    }

    if (resizable) {
        grip.draw(rx + rw - uiPx(18), ry + rh - uiPx(15), uiPx(7), uiPx(7), UiTheme.accent);
    } else {
        grip.hide();
    }
}
