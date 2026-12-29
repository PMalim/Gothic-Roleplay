// Editing one thing, with the save bar at the bottom.
import { attempt, fill, h } from "../dom.js";
import { groupedForm, typed, valueControl } from "../form/schema.js";
import { unfinishedIn } from "../form/typedRows.js";
import { icon } from "../ui/icons.js";
import { saveEntry } from "./api.js";
import { inWords } from "./problems.js";

/**
 * tab: description of the tab (section, type, groups or form). actions: buttons in the header.
 * onSaved(entry) gets the saved thing.
 */
export function entryForm(host, entry, tab, { catalog, actions = [], onSaved, heading = true, tools = {} }) {
    let current = entry;
    let holder = { json: structuredClone(entry.json) };
    let saved = JSON.stringify(entry.json);
    const isNew = () => current.version === "" && current.id !== "" && !current.isBase;
    const isDirty = () => isNew() || JSON.stringify(holder.json) !== saved;
    const name = h("h1", {});
    const state = h("span", { class: "muted" });
    const problem = h("p", { class: "error grow", role: "alert", style: { margin: 0 } });
    const save = h("button", { type: "button", class: "primary", onclick: store }, tr("Save"));
    const undo = h("button", { type: "button", onclick: () => { holder = { json: JSON.parse(saved) }; problem.textContent = ""; draw(); } }, tr("Undo changes"));
    const body = h("div", { class: "form" });

    function mark() {
        save.disabled = !isDirty();
        undo.disabled = !isDirty() || isNew();
        state.textContent = isNew() ? tr("Not saved yet") : current.isBase && !isDirty() ? tr("As in the game") : isDirty() ? tr("Unsaved changes") : tr("Saved");
        name.textContent = tab.nameOf?.({ ...current, json: holder.json }) || current.id;
    }

    function draw() {
        const context = { catalog, changed: mark, type: tab.section };
        const value = { get: () => holder.json, set: next => { holder.json = next ?? (Array.isArray(entry.json) ? [] : {}); mark(); } };
        if (tab.form) {
            fill(body, tab.form(holder.json, context, { ...tools, entry: current }));
            mark();
            return;
        }
        const schema = tab.schema?.(catalog, entry) ?? typed(tab.type);
        const groups = typeof tab.groups === "function" ? tab.groups(current) : tab.groups;
        fill(body, groups ? groupedForm(schema, holder.json, context, groups) : h("section", { class: "block" }, valueControl(schema, value, "*", { ...context, type: tab.section })));
        mark();
    }

    async function store() {
        const unfinished = unfinishedIn(body);
        problem.textContent = unfinished ? tr("Complete or remove the row in which something is missing.") : "";
        if (unfinished) {
            unfinished.focus();
            return;
        }
        save.disabled = true;
        const sent = structuredClone(holder.json);
        try {
            const result = await saveEntry(current, tab.section, current.id, sent);
            current = result.entry;
            saved = JSON.stringify(sent);
            await attempt(async () => result, tr("Saved. The game will load the changes in a moment."));
            onSaved?.(current);
        } catch (error) {
            problem.textContent = inWords(error.message);
        }
        mark();
    }

    fill(host, h("div", { class: "page" },
        heading && h("div", { class: "row" }, name, current.id && !(tab.nameOf?.(current) ?? "").includes(current.id) && h("code", { class: "muted" }, current.id), h("span", { class: "space" }),
            actions.map(([picture, text, act, kind]) => h("button", { type: "button", class: kind, onclick: () => act(current) }, icon(picture), text))),
        tab.about?.(current, catalog), body, h("div", { class: "savebar" }, save, undo, state, problem)));
    draw();
    return { isDirty, leave: () => { saved = JSON.stringify(holder.json); current = { ...current, version: current.version || "left" }; } };
}
