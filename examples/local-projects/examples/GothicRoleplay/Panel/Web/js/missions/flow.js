// The course of one mission: who gives it, what happens on the way, who receives it and what opens then.
import { loadEntries } from "../content/api.js";
import { attempt, fill, h } from "../dom.js";
import { DIALOGUES, isAbout } from "../dialogues/book.js";
import { dialogueHref, missionHref, newDialogueHref } from "../dialogues/links.js";
import { flowOf } from "../story/flow.js";
import { graphOf } from "../story/graph.js";
import { missionScope } from "../story/scope.js";
import { icon } from "../ui/icons.js";
import { MISSIONS } from "./book.js";

const SIDES = [
    ["startMission", tr("Nobody gives it yet."), tr("The dialogue that gives it"), id => ({ player: tr("Do you have any work for me?"), text: tr("I might have something."), when: { missionAvailable: id }, do: { startMission: id } })],
    ["finishMission", tr("Nobody receives it yet."), tr("The dialogue that ends it"), id => ({ player: tr("Done."), text: tr("Good work, {player}. This is for you."), when: { missionReady: id }, do: { finishMission: id } })],
];

const go = { open: (kind, id) => { location.hash = kind === "mission" ? missionHref(id) : dialogueHref(id); }, createDialogue: preset => { location.hash = newDialogueHref(preset); } };

/** tools: { open, createDialogue } from the sheet of a character; without them things open in their own views. */
export function missionFlow(entry, catalog, tools) {
    const { open, createDialogue } = tools.open ? tools : go;
    const host = h("div", { class: "rows" }, h("p", { class: "muted" }, tr("Loading...")));
    if (!entry.version) return fill(host, h("p", { class: "muted", style: { margin: 0 } }, tr("Save the mission, then you can add a dialogue that gives it.")));

    attempt(async () => {
        const [dialogues, missions] = await Promise.all([loadEntries(DIALOGUES), loadEntries(MISSIONS)]);
        const graph = graphOf(dialogues, missions);
        fill(host,
            SIDES.filter(([action]) => !dialogues.some(dialogue => isAbout(dialogue.json, action, entry.id))).map(([, none, add, preset]) =>
                h("div", { class: "row" }, h("span", { class: "muted" }, none), h("button", { type: "button", class: "small", onclick: () => createDialogue(preset(entry.id)) }, icon("add"), add))),
            flowOf(graph, missionScope(graph, entry.id), { dialogues, catalog, open }));
    }).then(result => { if (!result) fill(host, h("p", { class: "muted" }, tr("The dialogues could not be loaded."))); });
    return host;
}
