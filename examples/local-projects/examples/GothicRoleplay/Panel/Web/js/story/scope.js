// Which part of the diagram is needed: one mission from beginning to end, or everything around one character.
import { activeKey, dialogueKey, doneKey, isMission } from "./graph.js";

const near = (edges, key, side, other) => edges.filter(edge => edge[side] === key).map(edge => [edge[other], edge]);

/** Follows the arrows from the key start. Shows other missions but does not go into their history. */
function walk(edges, start, found, side, other, isAllowed = () => true) {
    const waiting = [start];
    while (waiting.length > 0) {
        for (const [key, edge] of near(edges, waiting.pop(), side, other)) {
            if (found.has(key) || !isAllowed(edge)) continue;
            found.add(key);
            if (!isMission(key)) waiting.push(key);
        }
    }
}

/** How to get the mission, what happens during it, who ends it and what opens after it. */
export function missionScope({ edges }, id) {
    const flow = edges.filter(edge => edge.kind !== "hides");
    const before = new Set([activeKey(id)]);
    walk(flow, activeKey(id), before, "to", "from");
    const found = new Set(before);
    // The refusals too: answers beside the one that gives the mission.
    for (const key of before) if (!isMission(key)) for (const [answer, edge] of near(flow, key, "from", "to")) if (edge.kind === "next") found.add(answer);
    walk(flow, activeKey(id), found, "from", "to");
    if (flow.some(edge => edge.to === doneKey(id))) {
        found.add(doneKey(id));
        walk(flow, doneKey(id), found, "from", "to", edge => edge.kind !== "needs");
    }
    return found;
}

/** Dialogues of the character and everything joined with them directly. */
export function personScope({ edges }, dialogues, missions = []) {
    const hers = new Set(dialogues.map(entry => dialogueKey(entry.id)));
    const found = new Set(missions.map(entry => activeKey(entry.id)));
    for (const { from, to } of edges) {
        if (!hers.has(from) && !hers.has(to)) continue;
        found.add(from);
        found.add(to);
    }
    return found;
}
