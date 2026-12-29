// The view "Behaviours": ready blocks, lines of professions and routines characters are made of.
import { blockForm } from "../behaviors/blockForm.js";
import { PROFESSION_LINES, professionForm } from "../behaviors/professionForm.js";
import { routineForm } from "../behaviors/routineForm.js";
import { KINDS } from "../behaviors/words.js";
import { deck } from "../content/deck.js";

const byName = (a, b) => (a.json.name ?? a.id).localeCompare(b.json.name ?? b.id, document.documentElement.lang);

export const BLOCKS = { path: "blocks.json", section: "blocks" };
export const PROFESSIONS = { path: "blocks.json", section: "professions" };
export const ROUTINES = { path: "routines.json", section: "routines" };

export const behaviors = deck({ title: tr("Behaviours"), base: "behaviors", tabs: [
    {
        id: "blocks", title: tr("Behaviour blocks"), ...BLOCKS, form: blockForm,
        hint: tr("A block is one ready behaviour, e.g. a way of fighting or a reaction to a drawn weapon. You attach it in the sheet of a character, on the 'Behaviours' tab, and can change its lines there. A change of the block here works for everybody who has it."),
        nameOf: entry => `${entry.id} (${entry.json.name})`, subOf: (entry, catalog) => `${entry.json.about ?? ""}${catalog?.blockUsers[entry.id] ? tr` Used by: ${catalog.blockUsers[entry.id]}.` : ""}`,
        rows: (entries, shown) => KINDS.flatMap(([kind, title]) => {
            const group = shown.filter(entry => (entry.json.kind ?? "Other") === kind).sort(byName);
            return group.length > 0 ? [{ title }, ...group.map(entry => ({ entry, depth: 0 }))] : [];
        }),
        make: { title: tr("New block"), start: name => ({ name, kind: "Other", about: "", do: [] }), rename: (json, name) => ({ ...json, name }) },
    },
    {
        id: "professions", title: tr("Professions"), ...PROFESSIONS, form: professionForm,
        hint: tr("The blocks are the same for everybody, and the profession decides what a character says. The id is the prefix from the game, e.g. BAU_950_LOBART is a BAU."),
        nameOf: entry => `${entry.id} (${entry.json.name})`, subOf: (entry, catalog) => tr`Characters: ${catalog?.professionUsers[entry.id] ?? 0}`,
        make: { title: tr("New profession"), start: name => ({ name, with: Object.fromEntries(PROFESSION_LINES.map(line => [line, line === "greetGesture" ? ["T_GREETNOV"] : ["..."]])) }), rename: (json, name) => ({ ...json, name }) },
    },
    {
        id: "routines", title: tr("Routines"), ...ROUTINES, form: routineForm,
        hint: tr("A routine is a ready day without places. In the sheet of a character you load it into its own day and choose where it does that. A later change of the routine here does not touch characters that already loaded it."),
        nameOf: entry => entry.json.name, subOf: entry => tr`${entry.json.day?.length ?? 0} entries`,
        make: { title: tr("New routine"), start: name => ({ name, day: [{ from: "06:00", to: "22:00", do: [{ pose: "S_LGUARD" }] }, { from: "22:00", to: "06:00", do: [{ mob: "BEDHIGH", seconds: [3600], otherwise: "S_SLEEPGROUND" }] }] }), rename: (json, name) => ({ ...json, name }) },
    },
] });
