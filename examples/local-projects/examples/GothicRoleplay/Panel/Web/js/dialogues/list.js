// The list of dialogues: grouped by character, with answers indented under the dialogue they follow.
import { byOrder, childrenOf, kindOf, ownersOf, parentsOf, whoText } from "./book.js";

const KIND_ORDER = ["Greeting", "Question", "Farewell"];
const inTalkOrder = (a, b) => KIND_ORDER.indexOf(kindOf(a.json)) - KIND_ORDER.indexOf(kindOf(b.json)) || byOrder(a, b);
/** Single characters first, then groups, and dialogues of everybody at the end. */
const groupTitles = [tr`Every: ${""}`, tr`Faction: ${""}`, tr`Group: ${""}`];
const rank = who => who === tr("Everybody") ? 2 : groupTitles.some(title => who.startsWith(title)) ? 1 : 0;
const byWho = (a, b) => rank(a) - rank(b) || a.localeCompare(b, document.documentElement.lang);

/** Rows of the list: { title } is the header of a character, { entry, depth } a dialogue. */
export function rowsOf(all, shown, wantedWho = "") {
    const isShown = new Set(shown);
    const byId = new Map(all.map(entry => [entry.id.toLowerCase(), entry]));
    // An answer may follow several dialogues; it stands under the first one.
    const parentOf = entry => parentsOf(entry).map(parent => byId.get(parent.toLowerCase())).find(Boolean);
    const groups = new Map();
    for (const entry of all) {
        if (parentOf(entry)) continue;
        const who = whoText(ownersOf(all, entry));
        if (wantedWho && who !== wantedWho) continue;
        if (!groups.has(who)) groups.set(who, []);
        groups.get(who).push(entry);
    }
    const rows = [];
    for (const [title, entries] of [...groups].sort(([a], [b]) => byWho(a, b))) {
        const placed = new Set();
        const found = [];
        const walk = (entry, depth) => {
            if (placed.has(entry)) return;
            placed.add(entry);
            if (isShown.has(entry)) found.push({ entry, depth });
            childrenOf(all, entry.id).filter(child => parentOf(child) === entry).forEach(child => walk(child, depth + 1));
        };
        entries.sort(inTalkOrder).forEach(entry => walk(entry, 0));
        if (found.length > 0) rows.push({ title, count: found.length }, ...found);
    }
    return rows;
}

export const peopleIn = entries => [...new Set(entries.map(entry => whoText(ownersOf(entries, entry))))].sort(byWho);
