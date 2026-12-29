// Dialogues about a visit of beasts: which there are, and ready ones to add.
import { codeFrom, withoutPrefix } from "../content/ids.js";
import { attempt, h } from "../dom.js";
import { titleOf, ownersOf, whoText } from "../dialogues/book.js";
import { shortName } from "../dialogues/create.js";
import { entriesOf } from "../npc/catalog.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";

const mentions = (value, id) => Array.isArray(value) ? value.some(item => mentions(item, id))
    : typeof value === "object" && value !== null ? Object.entries(value).some(([name, inner]) => ["beasts", "bounty", "payBounty"].includes(name) ? [inner].flat().some(visit => String(visit).toLowerCase() === id.toLowerCase()) : mentions(inner, id))
    : false;

/** Three lines: beasts are here, the pay, and a refusal for those not welcome. */
const readyTalks = (npc, visit) => [
    ["", { who: [npc], order: 8, player: tr("What is going on here?"), text: tr("Beasts! They have come right to us. Kill them and I will pay for every one."), when: { beasts: visit, attitude: ["friend", "neutral"] } }],
    ["_" + tr("pay"), { who: [npc], order: 6, player: tr("I have killed those beasts."), text: tr("A deal is a deal. Here is your gold."), when: { bounty: visit, attitude: ["friend", "neutral"] }, do: { payBounty: visit } }],
    ["_" + tr("refusal"), { who: [npc], order: 6, player: tr("I have killed those beasts."), text: tr("So what? Somebody like you gets nothing from me."), when: { bounty: visit, attitude: ["cold"] } }],
];

export const dialoguesAbout = (book, id) => book.dialogues.filter(dialogue => mentions([dialogue.json.when, dialogue.json.do], id));

export function talkPart(id, tools) {
    const { book } = tools;
    const about = dialoguesAbout(book, id);
    const add = h("button", { type: "button", class: "small", onclick: () => openFlyout(add, entriesOf("npcs"), {
        placeholder: tr("Who should talk about it and pay?"),
        choose: async npc => {
            // Dialogues point at the visit, so the game has to know it first.
            if (!await tools.save()) return;
            await attempt(async () => {
                for (const [ending, json] of readyTalks(npc, id)) await book.addDialogue(codeFrom(`${shortName(npc)}_${withoutPrefix(id, "visits")}${ending}`, "dialogues"), json);
            }, tr("Three dialogues were added. Change their words on the page 'Dialogues'."));
            tools.redraw();
        },
    }) }, icon("talk"), tr("Add talks about it and the pay"));
    return h("div", { class: "field" }, h("span", { class: "label" }, tr("Dialogues")),
        about.map(dialogue => h("a", { href: "#/dialogues/list/" + encodeURIComponent(dialogue.id) }, `${whoText(ownersOf(book.dialogues, dialogue))}: ${titleOf(dialogue)}`)),
        about.length === 0 && h("span", { class: "muted" }, tr("Nobody talks about it yet, so nobody pays.")),
        h("div", {}, add),
        h("span", { class: "hint" }, tr("Whoever is friendly or neutral pays. A distrustful one refuses.")));
}
