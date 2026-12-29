// Forgetting destroyed elements, and the list opened over the windows.
function Ui::forget(element) {
    if (focus == element) {
        setFocus(null);
    }

    if (hover == element) {
        hover = null;
        hideTip();
    }

    if (grabbed == element) {
        grabbed = null;
    }

    if (popup != null && popup.owner == element) {
        closePopup();
    }

    local index = windows.find(element);
    if (index != null) {
        windows.remove(index);
        updateCapture();
    }
}

function Ui::openPopup(owner, content) {
    closePopup();
    popup = { owner = uiWeak(owner), content = content };
    invalidate(true);
}

function Ui::closePopup() {
    if (popup == null) {
        return;
    }

    local old = popup;
    popup = null;
    old.content.destroy();

    if (old.owner != null && !old.owner.destroyed) {
        old.owner.repaint();
    }
}
