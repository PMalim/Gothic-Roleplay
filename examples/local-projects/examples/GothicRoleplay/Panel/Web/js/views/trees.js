// The view "Trees": the same editor as in the game under F4, in a frame, with a map instead of the camera.
import { fill, h } from "../dom.js";

function open(host, [npc]) {
    const address = id => "/trees/BT-EDITOR.HTML" + (id ? "#" + encodeURIComponent(id) : "");
    const frame = h("iframe", { class: "frame", title: tr("Behaviour tree editor"), src: address(npc) });
    fill(host, frame);
    return {
        params: ([id]) => { if (id) frame.contentWindow.postMessage({ openNpc: Number(id) }, location.origin); },
        isDirty: () => { try { return !frame.contentDocument.getElementById("doc-dirty").classList.contains("hidden"); } catch { return false; } },
    };
}

export const trees = { title: tr("Trees"), open };
