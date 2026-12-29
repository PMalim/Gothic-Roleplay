// The view "Dialogues": the list on the left, one dialogue on the right.
import { deck } from "../content/deck.js";
import { h, options } from "../dom.js";
import { DIALOGUES, linesOf, ownersOf, titleOf, whoText } from "../dialogues/book.js";
import { askDialogue } from "../dialogues/create.js";
import { dialogueForm } from "../dialogues/form.js";
import { badgesOf } from "../dialogues/links.js";
import { peopleIn, rowsOf } from "../dialogues/list.js";
import { entriesOf } from "../npc/catalog.js";
import { openFlyout } from "../ui/flyout.js";

let wantedWho = "";

const filter = (entries, redraw) => {
    const people = peopleIn(entries);
    if (!people.includes(wantedWho)) wantedWho = "";
    const select = h("select", { "aria-label": tr("Whose dialogues"), onchange: () => { wantedWho = select.value; redraw(); } }, options([["", tr("All characters")], ...people.map(who => [who, who])], wantedWho));
    return select;
};

/** With a character chosen on the list a new dialogue is theirs at once. */
function whoIsIt(button, entries) {
    const known = wantedWho && entries.find(entry => whoText(ownersOf(entries, entry)) === wantedWho);
    if (known) return Promise.resolve({ who: ownersOf(entries, known) });
    return new Promise(resolve => openFlyout(button, [{ id: "", name: tr("Every character in the game") }, ...entriesOf("speakers")], { placeholder: tr("Whom should the player talk to?"), choose: id => resolve(id ? { who: [id] } : {}) }));
}

export const dialogues = deck({ title: tr("Dialogues"), base: "dialogues", tabs: [{
    id: "list", title: tr("Dialogues"), ...DIALOGUES,
    hint: tr("A dialogue is one line of the player and the answer of a character. It has an id, requirements before and actions after, for example it gives a mission. Choose a dialogue from the list or add a new one. Changes work right after saving."),
    nameOf: titleOf, subOf: entry => entry.id, badgesOf: entry => badgesOf(entry.json),
    textOf: entry => [entry.json.player, ...linesOf(entry.json)].join(" "),
    rows: (entries, shown) => rowsOf(entries, shown, wantedWho), filter,
    form: dialogueForm,
    make: {
        title: tr("New dialogue"),
        ask: async ({ button, preset, entries }) => {
            const isKnown = preset?.who || preset?.after;
            return askDialogue({ ...preset, ...!isKnown && await whoIsIt(button ?? document.querySelector(".side-head button"), entries) }, entries);
        },
        rename: (json, title) => json.player ? { ...json, player: title } : json,
    },
}] });
