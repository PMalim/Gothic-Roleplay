// Which element takes the keys, which is under the mouse, and hints.
function Ui::typing() {
    return focus != null && focus.wantsText;
}

function Ui::setFocus(element) {
    if (focus == element) {
        return;
    }

    local before = focus;
    focus = uiWeak(element);
    _focusAt = getTickCount();

    if (before != null && !before.destroyed) {
        before.focused(false);
    }

    if (element != null) {
        element.focused(true);
    }

    blockChat(typing());
}

function Ui::moveFocus(step) {
    local window = activeWindow();
    local list = [];

    if (window == null) {
        return;
    }

    collectFocus(window, list);
    if (list.len() == 0) {
        return;
    }

    local index = focus == null ? null : list.find(focus);

    local target = list[index == null
        ? (step > 0 ? 0 : list.len() - 1)
        : (index + step + list.len()) % list.len()];

    reveal(target);
    setFocus(target);
}

function Ui::reveal(element) {
    local chain = [];
    for (local ancestor = element; ancestor.parent != null; ancestor = ancestor.parent) {
        chain.append(ancestor);
    }

    for (local i = chain.len() - 1; i >= 0; i--) {
        if (chain[i].parent instanceof UiPanel) {
            chain[i].parent.reveal(chain[i]);
            flush();
        }
    }
}

function Ui::collectFocus(element, list) {
    if (!element.visible || !element.enabled) {
        return;
    }

    if (element.focusable) {
        list.append(element);
    }

    foreach (child in element.focusChildren()) {
        collectFocus(child, list);
    }
}

function Ui::setHover(element) {
    if (hover == element) {
        return;
    }

    local before = hover;
    hover = uiWeak(element);
    _hoverAt = getTickCount();
    _tipUsed = false;
    hideTip();

    if (before != null && !before.destroyed) {
        before.repaint();
    }

    if (element != null) {
        element.repaint();
    }
}

function Ui::showTip(text) {
    _tip = UiTip({ text = text });
    _tip.open(mouseX, mouseY);
}

function Ui::dismissTip() {
    _tipUsed = true;
    hideTip();
}

function Ui::hideTip() {
    if (_tip != null) {
        local tip = _tip;
        _tip = null;
        tip.destroy();
    }
}
