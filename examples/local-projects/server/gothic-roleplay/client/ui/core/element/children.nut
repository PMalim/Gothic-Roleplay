// Adding, removing and destroying elements.
function UiElement::add(child) {
    if (destroyed || child.destroyed) {
        throw "UI: the element is already destroyed";
    }

    if (child.parent != null) {
        child.parent.detach(child);
    }

    child.parent = weakref();
    children.append(child);
    Ui.invalidate(true);
    return child;
}

function UiElement::detach(child) {
    local index = children.find(child);
    if (index == null) {
        return;
    }

    children.remove(index);
    child.parent = null;
    child.conceal();
    Ui.invalidate();
}

function UiElement::clear() {
    foreach (child in clone children) {
        child.destroy();
    }

    Ui.invalidate();
}

function UiElement::destroy() {
    if (destroyed) {
        return;
    }

    destroyed = true;
    foreach (child in clone children) {
        child.destroy();
    }

    children.clear();
    if (parent != null) {
        local index = parent.children.find(this);
        if (index != null) {
            parent.children.remove(index);
        }
    }

    parent = null;
    shown = false;

    foreach (view in _views) {
        view.release();
    }

    _views.clear();
    Ui.forget(this);
    dropReferences();
    Ui.invalidate();
}

function UiElement::dropReferences() {
    tag = null;
    responsive = null;
    _base = null;

    foreach (name in [
        "onClick", "onChange", "onSubmit", "onSelect", "onActivate", "onClose", "onPick",
        "onToggle", "onRebuild", "textFor",
    ]) {
        if (name in this) {
            this[name] = null;
        }
    }
}

function UiElement::root() {
    local element = this;
    while (element.parent != null) {
        element = element.parent;
    }

    return element;
}
