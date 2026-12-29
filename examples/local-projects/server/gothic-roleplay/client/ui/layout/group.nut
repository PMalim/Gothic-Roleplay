// Children under a title that can be folded.
class UiGroup extends UiPanel {
    title = "";
    open = true;
    collapsible = false;
    onToggle = null;
    line = null;
    caption = null;
    arrow = null;

    constructor(options = null) {
        padding = 8;
        base.constructor(options);
        focusable = collapsible;
    }

    function headPx() {
        return uiPx(24);
    }

    function prefW() {
        return uiMax(base.prefW(), uiTextWidth(title, UiTheme.font) + uiPx(40));
    }

    function prefH(width) {
        return headPx() + (open ? base.prefH(width) : 0);
    }

    function leastH(width) {
        return open ? headPx() + base.leastH(width) : headPx();
    }

    function build() {
        line = box(UiTheme.texFill);
        caption = glyphs(UiTheme.font);
        arrow = box(UiTheme.texDown);
    }

    function layout() {
        if (!open) {
            foreach (child in children) {
                child.conceal();
            }

            if (strip != null) {
                strip.hide();
            }

            barShown();
            return;
        }

        local pad = uiPx(padding);
        local head = headPx();
        layoutIn(rx + pad, ry + head + pad, rw - 2 * pad, rh - head - 2 * pad);
    }

    function barShown() {
        interactive = collapsible || scrolling();
    }

    function inHead(px, py) {
        return collapsible && contains(px, py) && py < ry + headPx();
    }

    function paint() {
        local lit = (inHead(Ui.mouseX, Ui.mouseY) && Ui.hover == this) || Ui.focus == this;
        local size = uiPx(14);
        local left = collapsible ? uiPx(20) : 0;

        if (collapsible) {
            arrow.texture(open ? UiTheme.texDown : UiTheme.texRight);
            arrow.draw(rx, ry + uiPx(4), size, size, lit ? UiTheme.fieldHover : UiTheme.field);
        } else {
            arrow.hide();
        }

        caption.draw(
            rx + left,
            ry + uiPx(2),
            uiEllipsis(title, UiTheme.font, rw - left),
            lit ? UiTheme.fieldFocus : UiTheme.title
        );

        line.draw(rx, ry + headPx() - uiPx(1), rw, uiMax(1, uiPx(1)), UiTheme.line);
    }

    function hit(px, py) {
        return inHead(px, py) ? this : base.hit(px, py);
    }

    function hovered(px, py) {
        repaint();
    }

    function focusChildren() {
        return open ? children : [];
    }

    function setOpen(on) {
        if (open == on) {
            return;
        }

        open = on;
        Ui.invalidate();

        if (onToggle != null) {
            local handler = onToggle;
            handler(this, open);
        }
    }

    function pressed(px, py) {
        if (inHead(px, py)) {
            setOpen(!open);
        } else {
            base.pressed(px, py);
        }
    }

    function key(code) {
        if (!collapsible || (code != KEY_SPACE && code != KEY_RETURN)) {
            return false;
        }

        setOpen(!open);
        return true;
    }
}

class UiSpacer extends UiElement {
    function prefW() {
        return 0;
    }

    function prefH(width) {
        return 0;
    }
}
