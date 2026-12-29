// The tab "Dialogues and missions" of a character. Everything is edited in place: on the list under the row, in the diagram
// under the picture.
import { loadEntries } from "../content/api.js";
import { ID_PATTERN, codeFrom } from "../content/ids.js";
import { attempt, dialog, field, fill, h, options } from "../dom.js";
import { DIALOGUES, isAbout, isPerson, kindOf, linesOf, ownersOf, titleOf, whoText } from "../dialogues/book.js";
import { askDialogue } from "../dialogues/create.js";
import { badgesOf, dialogueHref } from "../dialogues/links.js";
import { rowsOf } from "../dialogues/list.js";
import { segments } from "../form/controls.js";
import { goalsText, MISSIONS, titleOfMission } from "../missions/book.js";
import { icon } from "../ui/icons.js";
import { draftsOf } from "./drafts.js";
import { flowOf } from "./flow.js";
import { activeKey, dialogueKey, graphOf } from "./graph.js";
import { missionScope, personScope } from "./scope.js";

const LIST = "list", MAP = "map";
let lastMode = LIST;

/** key: the key of the character. Returns { element, isDirty }. */
export function workbench(key, catalog) {
    const story = { dialogue: [], mission: [] };
    const expanded = new Set();
    // Missions made here count as hers before any dialogue gives them.
    const added = new Set();
    let mode = lastMode;
    let wantedMission = "";
    let chosen = null;
    const body = h("div", { class: "form" });
    const element = h("div", { class: "form workbench" }, h("p", { class: "muted" }, tr("Loading...")));
    const drafts = draftsOf(story, catalog, { open: reveal, createDialogue }, draw);

    const hers = () => story.dialogue.filter(entry => ownersOf(story.dialogue, entry).some(owner => isPerson(key, owner)));
    const rolesOf = (mission, dialogues) => [["startMission", tr("gives it")], ["finishMission", tr("receives it")]].filter(([action]) => dialogues.some(entry => isAbout(entry.json, action, mission.id))).map(([, role]) => role);
    const missionsOf = dialogues => story.mission.filter(mission => added.has(mission.id) || rolesOf(mission, dialogues).length > 0);

    async function createDialogue(preset = {}) {
        const start = preset.after || preset.who ? preset : { who: [key], ...preset };
        const made = await askDialogue(start, story.dialogue);
        if (made) add("dialogue", made);
    }

    async function createMission() {
        const id = h("input", { name: "id", required: true, pattern: ID_PATTERN });
        const title = h("input", { name: "title", required: true, oninput: () => { id.value = codeFrom(title.value, "missions"); } });
        const values = await dialog(tr("New mission"), [field(tr("Name"), title), field("Id", id, tr("Dialogues refer to it by this."))], { confirm: tr("Next") });
        if (!values) return;
        added.add(values.id.trim());
        add("mission", { id: values.id.trim(), json: { title: values.title.trim(), reward: { gold: 50 } } });
    }

    const add = (kind, made) => attempt(async () => {
        drafts.add(kind, made);
        reveal(kind, made.id);
    });

    /** Opens a thing where one is working right now. */
    function reveal(kind, id) {
        if (!drafts.find(kind, id)) return;
        chosen = { kind, id };
        expanded.add(`${kind}:${id}`);
        draw();
        requestAnimationFrame(() => body.querySelector(mode === LIST ? `[data-row="${CSS.escape(`${kind}:${id}`)}"]` : ".chosen")?.scrollIntoView({ block: mode === LIST ? "start" : "nearest" }));
    }

    function toggle(kind, id) {
        const name = `${kind}:${id}`;
        if (expanded.delete(name)) drafts.close(kind, id);
        else expanded.add(name);
        draw();
    }

    function row(kind, entry, title, about, badges = [], depth = 0) {
        const name = `${kind}:${entry.id}`;
        const isOpen = expanded.has(name);
        return h("div", { class: "story", "data-row": name, style: { marginLeft: depth * 24 + "px" } },
            h("button", { type: "button", class: "head", "aria-expanded": String(isOpen), onclick: () => toggle(kind, entry.id) }, icon("chevron"),
                h("span", { class: "what" }, h("span", {}, title), about && h("span", { class: "hint" }, about)),
                !isOpen && drafts.isDirty(kind, entry.id) && h("span", { class: "badge unsaved" }, tr("unsaved")), badges),
            isOpen && drafts.editorOf(kind, entry.id));
    }

    const dialogueRow = (entry, depth, about) => row("dialogue", entry, titleOf(entry), about ?? (kindOf(entry.json) === "Question" && linesOf(entry.json)[0]), badgesOf(entry.json), depth);

    function list() {
        const own = hers();
        const missions = missionsOf(own);
        const others = story.dialogue.filter(entry => expanded.has("dialogue:" + entry.id) && !own.includes(entry));
        const otherMissions = story.mission.filter(entry => expanded.has("mission:" + entry.id) && !missions.includes(entry));
        const isEmpty = own.length === 0;
        return [
            block(tr("Dialogues"), h("button", { type: "button", class: "primary", onclick: () => createDialogue() }, icon("add"), tr("New dialogue")),
                isEmpty ? tr("This character has no dialogues of its own yet, it only answers shared questions.") : tr("Only of this character. Besides them it answers the shared questions of its group and of everybody."),
                rowsOf(story.dialogue, own).filter(item => item.entry).map(item => dialogueRow(item.entry, item.depth))),
            block(tr("Missions"), h("button", { type: "button", onclick: createMission }, icon("add"), tr("New mission")),
                missions.length === 0 ? tr("None of its dialogues gives or ends a mission.") : "",
                missions.map(entry => {
                    const roles = rolesOf(entry, own);
                    return row("mission", entry, titleOfMission(entry), tr`${roles.length > 0 ? tr`This character ${roles.join(" i ")}` : tr("No dialogue of this character gives it yet")}. ${goalsText(entry.json)}`);
                })),
            others.length + otherMissions.length > 0 && block(tr("Opened from other characters"), null, "", [
                ...others.map(entry => dialogueRow(entry, 0, whoText(ownersOf(story.dialogue, entry)))),
                ...otherMissions.map(entry => row("mission", entry, titleOfMission(entry), goalsText(entry.json)))]),
        ];
    }

    const block = (title, action, hint, rows) => h("section", { class: "block" }, h("header", {}, h("h3", {}, title), h("span", { class: "space" }), action), hint && h("div", { class: "hint" }, hint), h("div", { class: "rows" }, rows));

    function map() {
        const own = hers();
        const missions = missionsOf(own);
        if (!missions.some(mission => mission.id === wantedMission)) wantedMission = "";
        const graph = graphOf(story.dialogue, story.mission);
        const keys = wantedMission ? missionScope(graph, wantedMission) : personScope(graph, own, missions);
        const chosenKey = chosen && drafts.find(chosen.kind, chosen.id) ? chosen.kind === "mission" ? activeKey(chosen.id) : dialogueKey(chosen.id) : "";
        const picture = flowOf(graph, keys, { dialogues: story.dialogue, catalog, open: reveal, chosen: chosenKey });
        const alone = wantedMission ? [] : own.filter(entry => !keys.has(dialogueKey(entry.id)));
        const what = h("select", { "aria-label": tr("What to show"), onchange: () => { wantedMission = what.value; draw(); } }, options([["", tr("The whole character")], ...missions.map(mission => [mission.id, tr("Mission: ") + titleOfMission(mission)])], wantedMission));
        return [
            h("section", { class: "block" }, h("header", {}, h("h3", {}, tr("What follows from what")), what, h("span", { class: "space" }),
                h("button", { type: "button", onclick: createMission }, icon("add"), tr("New mission")), h("button", { type: "button", class: "primary", onclick: () => createDialogue() }, icon("add"), tr("New dialogue"))),
            h("div", { class: "hint" }, tr("Read from top to bottom. Click a card and it opens below the diagram. The diagram shows saved changes.")),
            picture ?? h("p", { class: "muted", style: { margin: 0 } }, tr("Dialogues joined by requirements, actions or a mission will appear here.")),
            alone.length > 0 && h("div", { class: "rows" }, h("div", { class: "hint" }, tr("No links, available independently of the rest:")), h("div", { class: "chips" }, alone.map(entry =>
                h("button", { type: "button", class: "small", "aria-pressed": String(chosenKey === dialogueKey(entry.id)), onclick: () => reveal("dialogue", entry.id) }, titleOf(entry)))))),
            chosenKey && h("section", { class: "block chosen" }, h("header", {}, h("h3", {}, chosen.kind === "mission" ? tr("Mission: ") + titleOfMission(drafts.find("mission", chosen.id)) : titleOf(drafts.find("dialogue", chosen.id))),
                chosen.kind === "dialogue" && h("span", { class: "muted" }, whoText(ownersOf(story.dialogue, drafts.find("dialogue", chosen.id))))),
            drafts.editorOf(chosen.kind, chosen.id)),
        ];
    }

    function draw() {
        const scroll = body.querySelector(".canvas")?.scrollLeft ?? 0;
        fill(body, mode === LIST ? list() : map());
        element.classList.toggle("on-map", mode === MAP);
        const canvas = body.querySelector(".workbench > .form > .block > .flow > .canvas");
        if (canvas) canvas.scrollLeft = scroll;
    }

    // Links inside the forms lead to the dialogues view; here they open in place.
    element.addEventListener("click", event => {
        const href = event.target.closest("a")?.getAttribute("href");
        const id = href?.startsWith(dialogueHref("")) && decodeURIComponent(href.slice(dialogueHref("").length));
        if (!id || event.ctrlKey || event.metaKey || event.shiftKey) return;
        event.preventDefault();
        reveal("dialogue", id);
    });

    attempt(async () => {
        [story.dialogue, story.mission] = await Promise.all([loadEntries(DIALOGUES), loadEntries(MISSIONS)]);
        const choice = { get: () => mode, set: next => { mode = lastMode = next; draw(); } };
        fill(element, segments(choice, [[LIST, tr("List")], [MAP, tr("Diagram")]]), body);
        draw();
    }).then(result => { if (!result) fill(element, h("p", { class: "muted" }, tr("The dialogues could not be loaded."))); });
    return { element, isDirty: drafts.isAnyDirty };
}
