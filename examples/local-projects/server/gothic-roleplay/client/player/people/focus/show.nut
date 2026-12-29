// Shows the plate instead of the focus name of the game.
Focus <- {
    plate = null,
    anchor = null,
    target = null,
    size = 1.0,
    seenAt = 0,
    hideAfter = 100,
};

function focusHide() {
    Focus.target = null;
    if (Focus.plate != null && Focus.plate.shown()) {
        Focus.plate.hide();
    }
}

function focusDraw(x, y) {
    if (Focus.target != null) {
        Focus.plate.draw(Focus.target, x, y, Focus.size, getTickCount());
    }
}

function focusShow(id, name) {
    if (Focus.plate == null) {
        Focus.plate = FocusPlate();
        Focus.anchor = FocusAnchor(focusDraw);
    }

    Focus.target = focusTarget(id, name);
    Focus.seenAt = getTickCount();
    Focus.anchor.attach(id);
}

addEventHandler("onRenderFocus", function(type, id, x, y, name) {
    cancelEvent();
    if (Ui.isOpen() || NpcbEditor.visible || NpcbCam.on || name == "") {
        focusHide();
        return;
    }

    focusShow(id, name);
});

addEventHandler("onRender", function() {
    if (Focus.target == null) {
        return;
    }

    if (getTickCount() - Focus.seenAt > Focus.hideAfter) {
        focusHide();
        return;
    }

    Focus.anchor.follow();
    if (!Focus.anchor.seen) {
        Focus.plate.hide();
    }
});
