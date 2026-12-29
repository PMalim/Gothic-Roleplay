// Lines of text above the head of one NPC.
class NpcbOverlay {
    projector = null;
    labels = null;
    speech = null;
    shown = false;
    npc = -1;
    top = 0.0;

    constructor(owner) {
        npc = owner;
        top = focusTopOf(owner) + FocusAnchorAbove;
        speech = NpcbSpeechText();
        labels = [];
        for (local i = 0; i < NpcbView.lines; i++) {
            local label = Label(0, 0, "");
            label.font = NpcbView.font;
            label.visible = false;
            labels.append(label);
        }

        projector = Projector3d(0.0, 0.0, 0.0, NpcbView.range);
        projector.onVisibilityChange = this.onVisibilityChange.bindenv(this);
        projector.onUpdate = this.onUpdate.bindenv(this);
    }

    function onVisibilityChange(visible) {
        shown = visible;
        foreach (label in labels) {
            label.visible = visible && label.text != "";
        }

        if (!visible) {
            speech.hide();
        }
    }

    function onUpdate(positionPx, distance) {
        local total = 0;
        foreach (label in labels) {
            if (label.text != "") {
                total += label.heightPx;
            }
        }

        local seen = npcbCamSees(positionPx.x, positionPx.y);
        foreach (label in labels) {
            label.visible = shown && seen && label.text != "";
        }

        local y = positionPx.y - total;
        if (shown && seen) {
            speech.draw(positionPx.x.tointeger(), y.tointeger() - (total > 0 ? 0 : npcbSpeechRoom(npc)));
        } else {
            speech.hide();
        }

        foreach (label in labels) {
            if (label.text == "") {
                continue;
            }

            label.setPositionPx(positionPx.x - label.widthPx / 2, y);
            y += label.heightPx;
        }
    }

    function line(index, text, r, g, b) {
        local label = labels[index];
        if (label.text != text) {
            label.text = text;
        }

        label.color.set(r, g, b);
        if (text == "") {
            label.visible = false;
        }
    }

    function place(x, y, z) {
        projector.position.set(x, y, z);
    }

    function destroy() {
        foreach (label in labels) {
            label.visible = false;
        }

        speech.release();
        labels = [];
        projector = null;
    }
}
