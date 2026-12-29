// A dark medallion with a ring: gold for the open channel, glowing when somebody has written in another one.
ChatTabSize <- 38;
ChatTabIcon <- 22;
ChatTabGround <- [14, 14, 15, 225];
ChatTabRing <- [112, 88, 52, 255];

class ChatTab extends UiElement {
    icon = "";
    active = false;
    unread = 0;
    onClick = null;

    glow = null;
    ground = null;
    image = null;
    ring = null;

    constructor(options = null) {
        interactive = true;
        keepsFocus = true;
        w = ChatTabSize;
        h = ChatTabSize;
        base.constructor(options);
    }

    function build() {
        glow = box(UiTheme.texHalo);
        ground = box(UiTheme.texBadge);
        image = box(icon);
        ring = box(UiTheme.texBadgeRing);
    }

    function tint() {
        if (active) {
            return UiTheme.flatGold;
        }

        if (unread > 0) {
            return UiTheme.flatUnread;
        }

        return Ui.hover == this ? UiTheme.flatLit : UiTheme.flatText;
    }

    function ringTint() {
        return active || unread > 0 || Ui.hover == this ? tint() : ChatTabRing;
    }

    function paint() {
        local size = uiPx(ChatTabIcon);
        local spread = rw / 2;

        if (unread > 0) {
            glow.draw(rx - spread, ry - spread, rw + 2 * spread, rh + 2 * spread, UiTheme.flatFlame);
        } else {
            glow.hide();
        }

        ground.draw(rx, ry, rw, rh, ChatTabGround);
        image.draw(rx + (rw - size) / 2, ry + (rh - size) / 2, size, size, tint());
        ring.draw(rx, ry, rw, rh, ringTint());
    }

    function released(px, py, inside) {
        if (inside && onClick != null) {
            local handler = onClick;
            handler(this);
        }
    }
}
