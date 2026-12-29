// What follows from the list of dialogues: whose a dialogue is, what comes after it, who gives a mission. The same rules as
// in Dialogues/DialogueBook.cs.
import { nameIn } from "../npc/catalog.js";

export const DIALOGUES = { path: "dialogues.json", section: "dialogues" };

const isSame = (one, other) => one.toLowerCase() === other.toLowerCase();
const isWordSign = sign => /[\p{L}\p{N}]/u.test(sign);

/** The beginning of the key of a character is enough. The same rule as in Rules/NpcKey.cs. */
export function isPerson(key, start) {
    if (!start || !key.toLowerCase().startsWith(start.toLowerCase())) return false;
    return key.length === start.length || !isWordSign(key[start.length]) || !isWordSign(start.at(-1));
}

export const kindOf = json => json.kind ?? "Question";
export const linesOf = json => [json.text ?? []].flat();
export const parentsOf = entry => entry.json.after ?? [];
export const childrenOf = (entries, id) => entries.filter(entry => parentsOf(entry).some(parent => isSame(parent, id))).sort(byOrder);
export const byOrder = (a, b) => (a.json.order ?? 0) - (b.json.order ?? 0);
const find = (entries, id) => entries.find(entry => isSame(entry.id, id));

/** An answer without "who" belongs to the same character as the dialogue before it. */
export function ownersOf(entries, entry, seen = new Set()) {
    if (entry.json.who?.length > 0 || seen.has(entry)) return entry.json.who ?? [];
    seen.add(entry);
    for (const parent of parentsOf(entry)) {
        const before = find(entries, parent);
        const owners = before ? ownersOf(entries, before, seen) : [];
        if (owners.length > 0) return owners;
    }
    return [];
}

export const whoText = owners => owners.length === 0 ? tr("Everybody") : owners.map(owner => nameIn("speakers", owner) || owner).join(", ");

export function titleOf(entry) {
    const { player } = entry.json;
    return kindOf(entry.json) === "Question" ? player || tr("(the player says nothing)") : linesOf(entry.json)[0] ?? tr("(no words)");
}

const actionsOf = json => [json.do ?? {}].flat().flatMap(Object.entries);
/** What an action of a dialogue is about, e.g. missions from startMission or the market from market. */
export const namedIn = (json, action) => actionsOf(json).filter(([name]) => isSame(name, action)).flatMap(([, value]) => [value].flat());
export const isAbout = (json, action, mission) => namedIn(json, action).some(id => isSame(id, mission));
export const isOnce = json => !!json.once || json.repeat?.times === 1;
