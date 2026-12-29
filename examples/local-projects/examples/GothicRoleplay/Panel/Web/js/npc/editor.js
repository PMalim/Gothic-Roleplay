// The editor of one character. An own character is one file, and one from the game has only changes.
import { get, post } from "../api.js";
import { attempt, confirmed, fill, h, tabs } from "../dom.js";
import { inWords } from "../content/problems.js";
import { objectForm } from "../form/schema.js";
import { unfinishedIn } from "../form/typedRows.js";
import { behaviorsEditor } from "./behaviors.js";
import { dayEditor } from "./day.js";
import { workbench } from "../story/workbench.js";

const PERSON = ["name", "label", "faction", "profession", "health", "strength", "skill", "fight", "melee", "armor"];
/** Fields only for own characters, because a resident from the game already has a body and a place. */
const ONLY_OWN = ["look", "beast", "placed", "attackRange", "sightRadius", "needs"];
const TABS = [["character", tr("Character")], ["behaviors", tr("Behaviours")], ["routine", tr("Routine")], ["dialogues", tr("Dialogues and missions")]];

export function openEditor(host, key, wantedTab, catalog) {
    let npc = null;
    let tab = TABS.some(([id]) => id === wantedTab) ? wantedTab : "character";
    let person = null;
    let saved = "";
    let closeTab = () => {};
    let isOpen = true;
    // Kept between the tabs, so unsaved dialogues survive a look at the day plan.
    let stories = null;
    const bar = h("div", { class: "savebar" });
    const body = h("div");
    const state = h("span", { class: "muted" });
    const problem = h("p", { class: "error grow", role: "alert", style: { margin: 0 } });
    const save = h("button", { class: "primary", onclick: store }, tr("Save"));
    const undo = h("button", { onclick: load }, tr("Undo changes"));

    const context = { catalog, changed: mark };
    const isPersonDirty = () => person !== null && JSON.stringify(person) !== saved;
    const isDirty = () => isPersonDirty() || (stories?.isDirty() ?? false);

    function mark() {
        save.disabled = undo.disabled = !isPersonDirty();
        state.textContent = isPersonDirty() ? tr("Unsaved changes") : tr("Saved");
    }

    async function load() {
        const loaded = await attempt(() => get("npc", { key }));
        if (!isOpen) return;
        if (!loaded) {
            fill(host, h("div", { class: "page" }, h("p", { class: "muted" }, tr("This character could not be loaded. If it was just made, try again in a moment.")), h("div", {}, h("button", { onclick: load }, tr("Try again")))));
            return;
        }
        npc = loaded;
        person = npc.isOwn ? npc.file.json : npc.resident;
        saved = JSON.stringify(person);
        problem.textContent = "";
        drawPage();
    }

    function drawPage() {
        const map = npc.state?.map;
        const isChanged = npc.resident && JSON.stringify(npc.resident) !== JSON.stringify(npc.original);
        fill(host, h("div", { class: "page" },
            h("div", { class: "row" }, h("h1", {}, person?.name ?? map?.name ?? key), h("span", { class: "muted" }, person?.label ?? map?.label), h("span", { class: "space" }),
                map && h("button", { onclick: () => { location.hash = `#/map/n${map.i}`; } }, tr("On the map")),
                map && h("button", { onclick: () => { location.hash = `#/trees/${map.i}`; } }, tr("Behaviour tree")),
                isChanged && h("button", { onclick: restore }, tr("Restore from the game")),
                npc.isOwn && h("button", { class: "danger", onclick: remove }, tr("Remove the character"))),
            h("p", { class: "muted", style: { margin: 0 } }, describe()),
            h("div", { id: "npc-tabs" }), body,
            person && fill(bar, save, undo, state, problem)));
        drawTab();
        mark();
    }

    function describe() {
        const own = tr`Own character (${npc.file?.id}).${person?.placed === false ? tr` Does not stand in the world, the command /spawn ${npc.file?.id} summons it.` : ""}`;
        return npc.isOwn ? own : tr`Resident from the game (${key}). Changes survive a new mapping of the world.`;
    }

    function drawTab() {
        closeTab();
        closeTab = () => {};
        fill(document.getElementById("npc-tabs"), tabs(TABS, tab, next => { tab = next; drawTab(); }));
        fill(body, { character: personTab, behaviors: behaviorsTab, routine: dayTab, dialogues: () => (stories ??= workbench(key, catalog)).element }[tab]());
        // Dialogues have their own save buttons.
        bar.hidden = tab === "dialogues" && !isPersonDirty();
    }

    const gone = () => h("p", { class: "muted" }, tr("This character is no longer in the files of the world. It disappears after the next save."));

    function behaviorsTab() {
        if (!person) return gone();
        // An untouched character has to stay unchanged.
        const list = person.behaviors ?? [];
        return behaviorsEditor(list, key, { catalog, professionOf: () => person.profession, changed: () => { person.behaviors = list; mark(); } });
    }

    function personTab() {
        if (!person) return gone();
        const form = objectForm(catalog.schema, person, context, { shown: PERSON, hidden: ["day", "behaviors", ...(npc.isOwn ? [] : ONLY_OWN)] });
        return h("div", { class: "form" }, form);
    }

    function dayTab() {
        if (!person) return gone();
        person.day ??= [];
        const editor = dayEditor(person.day, context);
        closeTab = editor.close;
        return editor.element;
    }

    async function store() {
        const unfinished = unfinishedIn(body);
        problem.textContent = unfinished ? tr("Complete or remove the row in which something is missing.") : "";
        if (unfinished) {
            unfinished.focus();
            return;
        }
        const sent = JSON.stringify(person);
        save.disabled = true;
        try {
            const result = npc.isOwn
                ? await post("npc/file", { id: npc.file.id, json: JSON.parse(sent), version: npc.file.version })
                : await post("npc/resident", { key, json: JSON.parse(sent), version: npc.residentVersion });
            if (npc.isOwn) npc.file.version = result.version;
            else npc.residentVersion = result.version;
            saved = sent;
            await attempt(async () => result, tr("Saved. The game will load the changes in a moment."));
        } catch (error) {
            problem.textContent = inWords(error.message);
        }
        mark();
    }

    async function restore() {
        if (!await confirmed(tr("Restore from the game?"), tr("The changes of this character disappear: data, behaviours and routine. Dialogues stay."), tr("Restore"))) return;
        if (await attempt(() => post("npc/resident", { key, json: npc.original, version: npc.residentVersion }), tr("The character is again as in the game."))) setTimeout(load, 1200);
    }

    async function remove() {
        if (!await confirmed(tr("Remove the character?"), tr`It disappears from the world together with its dialogues. Missions stay. A copy stays in player-data/panel-backups on the server.`, tr("Remove"))) return;
        if (await attempt(() => post("npc/delete", { id: npc.file.id, version: npc.file.version }), tr("The character was removed."))) {
            saved = JSON.stringify(person);
            location.hash = "#/characters";
        }
    }

    load();
    return { close: () => { isOpen = false; closeTab(); }, isDirty };
}
