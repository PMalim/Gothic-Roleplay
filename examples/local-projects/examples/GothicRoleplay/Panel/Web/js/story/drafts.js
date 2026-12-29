// Open forms of dialogues and missions. Each saves on its own and remembers unsaved changes, also when folded.
import { saveEntry } from "../content/api.js";
import { entryForm } from "../content/entryForm.js";
import { attempt, confirmed, h } from "../dom.js";
import { DIALOGUES, titleOf } from "../dialogues/book.js";
import { dialogueForm } from "../dialogues/form.js";
import { MISSIONS, titleOfMission } from "../missions/book.js";
import { missionForm } from "../missions/form.js";
import { icon } from "../ui/icons.js";

const KINDS = {
    dialogue: { ...DIALOGUES, form: dialogueForm, nameOf: titleOf },
    mission: { ...MISSIONS, form: missionForm, nameOf: titleOfMission },
};
const keyOf = (kind, id) => `${kind}:${id.toLowerCase()}`;

/** story: { dialogue: [], mission: [] } loaded things, drafts replaces them. changed() after saving, adding and removing. */
export function draftsOf(story, catalog, tools, changed) {
    const opened = new Map();

    const find = (kind, id) => story[kind].find(entry => entry.id.toLowerCase() === id.toLowerCase());

    function make(kind, entry) {
        const host = h("div", { class: "editor" });
        const tab = KINDS[kind];
        const form = h("div");
        const editor = entryForm(form, entry, tab, {
            catalog, heading: false,
            tools: { ...tools, entries: () => story.dialogue, create: tools.createDialogue },
            onSaved: saved => stored(kind, entry.id, saved),
        });
        host.append(h("div", { class: "row" }, h("code", { class: "muted" }, entry.id), h("span", { class: "space" }),
            h("button", { type: "button", class: "small danger", onclick: () => remove(kind, entry.id) }, icon("trash"), tr("Remove"))), form);
        return { kind, id: entry.id, host, editor };
    }

    /** The forms show other dialogues too, e.g. answers. Those without changes are simply made anew. */
    function forgetClean(kept = null) {
        for (const [key, item] of opened) if (item !== kept && !item.editor.isDirty()) opened.delete(key);
    }

    function stored(kind, id, saved) {
        const wasNew = find(kind, id).version === "";
        story[kind] = story[kind].map(entry => entry.id === id ? saved : entry);
        forgetClean(wasNew ? null : opened.get(keyOf(kind, id)));
        changed();
    }

    async function remove(kind, id) {
        const entry = find(kind, id);
        const name = KINDS[kind].nameOf(entry);
        if (entry.version) {
            if (!await confirmed(tr`Remove '${name}'?`, tr("It disappears from the world right away. The previous version stays in player-data/panel-backups on the server."), tr("Remove"))) return;
            if (!await attempt(() => saveEntry(entry, KINDS[kind].section, entry.id, null), tr("Removed."))) return;
        }
        story[kind] = story[kind].filter(item => item !== find(kind, id));
        opened.delete(keyOf(kind, id));
        forgetClean();
        changed();
    }

    return {
        find,
        /** The element with the form, the same in every call. */
        editorOf(kind, id) {
            const key = keyOf(kind, id);
            if (!opened.has(key)) opened.set(key, make(kind, find(kind, id)));
            return opened.get(key).host;
        },
        /** A folded form without changes can be forgotten. */
        close(kind, id) {
            const item = opened.get(keyOf(kind, id));
            if (item && !item.editor.isDirty()) opened.delete(keyOf(kind, id));
        },
        isDirty: (kind, id) => opened.get(keyOf(kind, id))?.editor.isDirty() ?? false,
        isAnyDirty: () => [...opened.values()].some(item => item.editor.isDirty()),
        /** A new thing lives on the page until it is saved. */
        add(kind, { id, json }) {
            if (find(kind, id)) throw new Error(tr`'${id}' already exists.`);
            story[kind] = [...story[kind], { path: KINDS[kind].path, id, json, version: "" }];
            forgetClean();
        },
    };
}
