// A window without a frame, with a background as dark as the player wants.
class ChatWindow extends UiWindow {
    fill = null;
    border = null;
    idleTint = null;

    constructor(options = null) {
        keepsFocus = true;
        frameless = true;
        movable = false;
        capture = false;
        scroll = "none";
        base.constructor(options);
    }

    function setBack(percent) {
        local color = UiTheme.flatPanel;
        idleTint = percent > 0 ? [color[0], color[1], color[2], 255 * percent / 100] : null;
        repaint();
    }

    function close() {
        if (capture) {
            tag.stop();
        }
    }

    function build() {
        fill = box(UiTheme.texPanel);
        border = outline();
    }

    function paint() {
        if (!capture) {
            border.hide();
            if (idleTint != null) {
                fill.draw(rx, ry, rw, rh, idleTint);
            } else {
                fill.hide();
            }

            return;
        }

        fill.draw(rx, ry, rw, rh, UiTheme.flatChat);
        border.draw(rx, ry, rw, rh, uiMax(1, uiPx(1)), UiTheme.flatChatEdge);
    }
}
