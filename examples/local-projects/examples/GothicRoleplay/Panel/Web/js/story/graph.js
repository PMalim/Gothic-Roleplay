// What follows from what: dialogues and missions as points, requirements and actions as arrows between them.
// A mission is two points, "s:" in progress and "e:" finished, so the diagram always flows one way.
import { namedIn, parentsOf } from "../dialogues/book.js";

export const dialogueKey = id => "d:" + id.toLowerCase();
export const activeKey = id => "s:" + id.toLowerCase();
export const doneKey = id => "e:" + id.toLowerCase();
export const isMission = key => !key.startsWith("d:");

const namesOf = value => typeof value === "object" && value !== null && !Array.isArray(value) ? Object.keys(value) : [value ?? []].flat();

/** Requirements with the nested ones: [name, value, whether reversed]. */
function* requirementsOf(when, isDenied = false) {
    for (const [name, value] of Object.entries(when ?? {})) {
        const key = name.toLowerCase();
        if (key === "any") for (const set of value) yield* requirementsOf(set, isDenied);
        else if (key === "not") yield* requirementsOf(value, !isDenied);
        else yield [key, value, isDenied];
    }
}

const actionsOf = json => [json.do ?? {}].flat().flatMap(Object.entries);

/** A fact or counter → the dialogues that write it. */
function factsIn(dialogues) {
    const facts = new Map();
    for (const { id, json } of dialogues) {
        for (const [name, value] of actionsOf(json)) {
            if (!["remember", "count"].includes(name.toLowerCase())) continue;
            for (const fact of namesOf(value)) facts.set(fact.toLowerCase(), [...facts.get(fact.toLowerCase()) ?? [], dialogueKey(id)]);
        }
    }
    return facts;
}

/**
 * { nodes: Map(key → { key, entry }), edges: [{ from, to, kind, why }] }.
 * kind: "next" an answer right after, "needs" unlocks, "mission" the course of a mission, "hides" hides.
 */
export function graphOf(dialogues, missions) {
    const nodes = new Map();
    const edges = new Map();
    const facts = factsIn(dialogues);
    for (const entry of dialogues) nodes.set(dialogueKey(entry.id), { key: dialogueKey(entry.id), entry });
    for (const entry of missions) for (const key of [activeKey(entry.id), doneKey(entry.id)]) nodes.set(key, { key, entry });

    function link(from, to, kind, why) {
        // A broken reference is for the game to report, not for the picture.
        if (from === to || !nodes.has(from) || !nodes.has(to) || edges.has(from + ">" + to)) return;
        edges.set(from + ">" + to, { from, to, kind, why });
    }

    for (const entry of dialogues) {
        const here = dialogueKey(entry.id);
        for (const parent of parentsOf(entry)) link(dialogueKey(parent), here, "next", tr("answer right after"));
        for (const mission of namedIn(entry.json, "startMission")) link(here, activeKey(mission), "mission", tr("gives the mission"));
        for (const mission of namedIn(entry.json, "finishMission")) {
            link(activeKey(mission), here, "mission", tr("when the goals are done"));
            link(here, doneKey(mission), "mission", tr("ends the mission"));
        }
        for (const [name, value, isDenied] of requirementsOf(entry.json.when)) requirement(here, name, value, isDenied);
    }

    function requirement(here, name, value, isDenied) {
        const unlocks = isDenied ? "hides" : "needs";
        const isHiding = ["nodialogue", "nofact"].includes(name) !== isDenied;
        const kind = isHiding ? "hides" : "needs";
        if (["dialogue", "nodialogue", "dialoguecount"].includes(name)) for (const id of namesOf(value)) link(dialogueKey(id), here, kind, isHiding ? tr("hides this dialogue") : tr("unlocks this dialogue"));
        else if (["fact", "nofact", "counter"].includes(name)) for (const fact of namesOf(value)) for (const from of facts.get(fact.toLowerCase()) ?? []) link(from, here, kind, tr`remembers '${fact}'`);
        else if (name === "cooldown") for (const from of facts.get(String(value.fact).toLowerCase()) ?? []) link(from, here, unlocks, tr`after ${value.minutes} min from '${value.fact}'`);
        else if (isDenied) return;
        else if (["missionactive", "missionready"].includes(name)) for (const id of namesOf(value)) link(activeKey(id), here, "mission", name === "missionready" ? tr("when the goals are done") : tr("during the mission"));
        else if (name === "missiondone") for (const id of namesOf(value)) link(doneKey(id), here, "mission", tr("after finishing the mission"));
    }

    for (const { id, json } of missions) {
        const finishing = dialogues.filter(entry => namedIn(entry.json, "finishMission").some(mission => activeKey(mission) === activeKey(id)));
        for (const task of Object.keys(json.tasks ?? {})) {
            link(activeKey(id), dialogueKey(task), "mission", tr("goal of the mission"));
            for (const entry of finishing) link(dialogueKey(task), dialogueKey(entry.id), "needs", tr("needed to hand the mission in"));
        }
    }
    return { nodes, edges: [...edges.values()] };
}
