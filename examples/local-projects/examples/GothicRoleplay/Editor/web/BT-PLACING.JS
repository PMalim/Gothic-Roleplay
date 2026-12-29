// Placing with a preview: the mouse and keys go to npc/placing/ in the game, which draws the preview and the ring around it.
// An owner is a tab: { what, placed(x, y, z, yaw) }. In the web panel there is a map instead, so only clicks work there.
(() => {
"use strict";

const STEP = 15;
const FINE_STEP = 1;
const LIFT = 5;
const FINE_LIFT = 1;
const SAVE_DELAY = 400;

window.BTE_PLACING = ({ game, changed }) => {
    const hasPreview = window.BTE_HAS_PREVIEW !== false;
    let owner = null;
    let mode = null;         // "follow": the preview goes with the cursor; "hold": the ring turns an object that stands
    let isHot = false;       // the cursor is over the ring
    let isGrabbed = false;
    let queued = null;
    let saving = 0;
    let report = null;

    const at = event => [event.clientX / window.innerWidth, event.clientY / window.innerHeight];

    function shape({ kind, model, pitch = 0, roll = 0, scale = 1, count = 1, spread = 0 }) {
        if (hasPreview) game("npcbPlaceShape", kind, model, pitch, roll, scale, count, spread);
    }

    // A focused field or list would take W, A, S and D away from the camera.
    function leaveField() {
        const active = document.activeElement;
        if (active && active.matches("input, textarea, select")) active.blur();
    }

    document.addEventListener("change", event => {
        if (mode && event.target.matches("select")) leaveField();
    });

    function setMode(next, nextOwner) {
        mode = next;
        owner = nextOwner;
        isHot = isGrabbed = false;
        queued = null;
        document.body.classList.toggle("pointing", mode === "follow");
        document.body.classList.remove("ring");
        changed();
    }

    function flush() {
        clearTimeout(saving);
        if (!report) return;
        const { target, values } = report;
        report = null;
        target.placed(...values);
    }

    function stop() {
        if (!mode) return;
        flush();
        if (hasPreview) game("npcbPlaceStop");
        setMode(null, null);
    }

    function move(event) {
        const isWaiting = queued !== null;
        queued = at(event);
        if (isWaiting) return;
        requestAnimationFrame(() => {
            if (queued && mode) game("npcbPlaceMove", ...queued);
            queued = null;
        });
    }

    return {
        hasPreview,
        get mode() { return mode; },
        get isGrabbed() { return isGrabbed; },
        isOwner: who => owner === who,
        shape,
        stop,
        // id and yaw: an object that already stands there and is to be carried.
        start(who, look, id = "", yaw = null) {
            stop();
            shape(look);
            if (hasPreview) game("npcbPlaceStart", who.what, id, yaw ?? -1);
            setMode("follow", who);
        },
        hold(who, look, id, { x, y, z, yaw }) {
            stop();
            if (!hasPreview) return;
            shape(look);
            game("npcbPlaceHold", who.what, id, x, y, z, yaw ?? 0);
            setMode("hold", who);
        },
        // Each of these returns true when the event is used up.
        down(event) {
            if (!mode || event.button !== 0 || (mode === "hold" && !isHot)) return false;
            if (!hasPreview) {
                game("npcbCamPlaceClick", owner.what, ...at(event));
                return true;
            }

            isGrabbed = true;
            game("npcbPlaceGrab", ...at(event));
            return true;
        },
        move(event) {
            if (!mode || !hasPreview) return false;
            if (isGrabbed && !event.buttons) return this.up(event);
            if (mode === "follow") leaveField();
            move(event);
            return isGrabbed || mode === "follow";
        },
        up(event) {
            if (!isGrabbed) return false;
            game("npcbPlaceMove", ...at(event));
            queued = null;
            isGrabbed = false;
            game("npcbPlaceDrop");
            return true;
        },
        wheel(event) {
            if (!mode || !hasPreview || event.ctrlKey) return false;
            const step = event.shiftKey ? FINE_STEP : STEP;
            // Shift turns the wheel sideways in some systems.
            game("npcbPlaceTurn", (event.deltaY || event.deltaX) < 0 ? step : -step);
            return true;
        },
        key(event) {
            if (!mode || !hasPreview || (event.key !== "PageUp" && event.key !== "PageDown")) return false;
            const step = event.shiftKey ? FINE_LIFT : LIFT;
            game("npcbPlaceLift", event.key === "PageUp" ? step : -step);
            return true;
        },
        ring(on) {
            isHot = !!on;
            document.body.classList.toggle("ring", isHot && mode === "hold");
        },
        // The game tells where the object stands. Turning with the wheel comes in small steps, saved together.
        placed(what, x, y, z, yaw) {
            if (!owner || owner.what !== what) return false;
            if (mode === "follow") {
                owner.placed(x, y, z, yaw);
                return true;
            }

            report = { target: owner, values: [x, y, z, yaw] };
            clearTimeout(saving);
            saving = setTimeout(flush, SAVE_DELAY);
            return true;
        },
    };
};
})();
