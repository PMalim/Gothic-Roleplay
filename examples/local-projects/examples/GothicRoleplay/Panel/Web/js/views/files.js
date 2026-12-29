// The view "Files": behaviors/ as text, checked before saving.
import { get, post } from "../api.js";
import { attempt, fill, h } from "../dom.js";

function open(host, params) {
    let file = null;
    let text = null;
    const list = h("ul", { class: "list" });
    const content = h("div", { class: "content" });
    fill(host, h("div", { class: "split" }, h("aside", { class: "side" }, h("div", { class: "side-head" }, h("h2", {}, tr("World files")), h("span", { class: "muted" }, tr("Saving works at once, without a restart."))), list), content));

    const isDirty = () => file !== null && text !== null && text.value !== file.text;

    async function drawList(chosen) {
        const result = await attempt(() => get("files"));
        if (result) fill(list, result.files.map(item => h("li", {}, h("button", {
            "aria-current": item.path === chosen ? "true" : null,
            onclick: () => { location.hash = "#/files/" + encodeURIComponent(item.path); },
        }, h("span"), h("span", { class: "name" }, item.path), h("span", { class: "muted" }, item.isGenerated ? tr("preview") : "")))));
    }

    async function show([path]) {
        file = null;
        drawList(path);
        if (!path) {
            fill(content, h("div", { class: "page" }, h("p", { class: "muted" }, tr("Choose a file. A broken file is not saved: the server tries to load it first."))));
            return;
        }
        const loaded = await attempt(() => get("file", { path }));
        if (!loaded) return;
        file = loaded;
        const isGenerated = ["khorinis.json", "gothic-items.json", "gothic-stations.json", "gothic-chests.json", "npc.schema.json"].includes(path);
        const state = h("span", { class: "muted" }, isGenerated ? tr("This file is made by itself from the game files.") : "");
        const problem = h("p", { class: "error", role: "alert", style: { margin: "0" } });
        const save = h("button", { class: "primary", disabled: true, onclick: store }, tr("Save"));
        const check = h("button", { onclick: async () => { problem.textContent = ""; await verify(() => post("file/check", { path, text: text.value }), tr("The file is correct.")); } }, tr("Check"));
        text = h("textarea", { class: "code", spellcheck: "false", readonly: isGenerated, "aria-label": path, value: file.text, oninput: () => mark(), onkeydown: event => {
            if (event.ctrlKey && event.key.toLowerCase() === "s") { event.preventDefault(); if (!save.disabled) store(); }
        } });
        // The textarea unifies line ends, so compare with what it really holds.
        file.text = text.value;
        fill(content, h("div", { style: { display: "grid", gridTemplateRows: "auto auto minmax(0, 1fr)", gap: ".7rem", height: "100%", padding: "1rem" } },
            h("div", { class: "row" }, h("h2", {}, path), state, h("span", { class: "space" }), !isGenerated && check, !isGenerated && save), problem, text));

        function mark() {
            save.disabled = !isDirty();
            state.textContent = isDirty() ? tr("unsaved changes") : "";
        }

        async function verify(work, done) {
            try {
                const result = await work();
                await attempt(async () => result, done);
                return result;
            } catch (error) {
                problem.textContent = error.message;
                return null;
            }
        }

        async function store() {
            problem.textContent = "";
            const sent = text.value;
            const result = await verify(() => post("file", { path, text: sent, version: file.version }), tr("Saved."));
            if (result) {
                file = { ...file, text: sent, version: result.version };
                mark();
            }
        }
    }

    show(params);
    return { params: show, isDirty };
}

export const files = { title: tr("Files"), open };
