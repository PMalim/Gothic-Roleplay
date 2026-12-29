// The NPC under the mouse and choosing it with a click.
function npcbCamHover(nx, ny) {
    if (!NpcbCam.on) {
        return;
    }

    local x = npcbCamNum(nx);
    local over = x < 0.0 ? -1 : npcbCamAt(x, npcbCamNum(ny));

    if (over == NpcbCam.hover) {
        return;
    }

    NpcbCam.hover = over;
    if (NpcbEditor.browser != null) {
        try {
            NpcbEditor.browser.call("bteHover", over.tostring());
        } catch (error) {}
    }
}

function npcbCamPick(nx, ny) {
    if (!NpcbCam.on || NpcbEditor.browser == null) {
        return;
    }

    local id = npcbCamAt(npcbCamNum(nx), npcbCamNum(ny));
    if (id >= 0) {
        NpcbEditor.browser.call("bteScenePick", id.tostring());
    }
}
