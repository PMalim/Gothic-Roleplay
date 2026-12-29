// One dialogue: who says what, requirements before, actions after, answers of the player.
import { fill, group, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { linesInput, numberInput, segments, textInput } from "../form/controls.js";
import { entityChips } from "../form/entity.js";
import { repeatInput, repeatOf } from "../form/repeat.js";
import { rulesEditor } from "../form/rules.js";
import { icon } from "../ui/icons.js";
import { childrenOf, kindOf, linesOf, parentsOf, titleOf } from "./book.js";
import { dialogueCard, dialogueHref } from "./links.js";

const KINDS = [["Question", tr("The player starts")], ["Greeting", tr("The character greets the player")], ["Farewell", tr("The character says goodbye")]];

const section = (title, hint, ...content) => h("section", { class: "block" }, h("header", {}, h("h3", {}, title)), hint && h("div", { class: "hint" }, hint), content);

/** tools: { entry, entries(), create(json) } from the view of the list. */
export function dialogueForm(json, context, tools) {
    const host = h("div", { class: "form" });
    const isAnswer = () => (json.after ?? []).length > 0;

    function changeKind(kind) {
        if (kind === "Question") delete json.kind;
        else {
            json.kind = kind;
            // The game refuses a greeting with the player's words.
            delete json.player;
            delete json.after;
        }
        context.changed();
        draw();
    }

    function words() {
        const isQuestion = kindOf(json) === "Question";
        return section(tr("Dialogue"), isAnswer() && [tr("The player's answer right after: "), parentsOf({ json }).map((id, index) => [index > 0 && tr(" or "), h("a", { href: dialogueHref(id) }, tr`'${nameOfParent(id)}'`)])],
            group(tr("With whom"), entityChips(bind(json, "who", context.changed), "speakers", { isAlwaysList: true, add: tr("Character or group") }), isAnswer() ? tr("Empty: the same character as a moment ago.") : tr("Empty: every character in the game.")),
            !isAnswer() && group(tr("Who starts"), segments({ get: () => kindOf(json), set: changeKind }, KINDS)),
            isQuestion && group(tr("The player says"), textInput(bind(json, "player", context.changed), { placeholder: tr("e.g. Who are you?") })),
            group(isQuestion ? tr("The character answers") : tr("The character says"), linesInput(bind(json, "text", context.changed)), tr("{player} is the player's name, {name} the character's name, {left:mission-id} is what the mission still needs.")),
            group(tr("How many times"), repeatInput(repeatOf(json, context.changed)), tr("Each player separately, with each character separately.")));
    }

    const nameOfParent = id => {
        const parent = tools.entries().find(entry => entry.id.toLowerCase() === id.toLowerCase());
        return parent ? titleOf(parent) : id;
    };

    const rules = (role, title, hint, empty, quick) => section(title, hint, rulesEditor(bind(json, role, context.changed), role, context, { empty, quick }));

    function answers() {
        const { entry } = tools;
        const found = childrenOf(tools.entries(), entry.id);
        return section(tr("The player's answers right after it"), found.length > 0 ? tr("The player now sees only these instead of the main list.") : tr("None: the player returns to the main list of questions."),
            found.length > 0 && h("div", { class: "rows" }, found.map(answer => dialogueCard(answer, linesOf(answer.json)[0]))),
            h("div", {}, h("button", { type: "button", class: "small", disabled: !entry.version, title: entry.version ? null : tr("Save this dialogue first"), onclick: () => tools.create({ after: [entry.id], order: (found.at(-1)?.json.order ?? 0) + 10 }) }, icon("add"), tr("Add an answer")),
                !entry.version && h("span", { class: "hint" }, tr(" Save this dialogue first."))));
    }

    const more = () => h("details", { class: "block" }, h("summary", {}, icon("chevron"), h("span", { class: "what" }, tr("Order and place in the conversation"))), h("div", { class: "inside" },
        group(tr("Place on the list"), numberInput(bind(json, "order", context.changed), { isWhole: true, placeholder: "0" }), tr("A smaller number stands higher. Of several matching greetings or dialogues with the same words of the player the first one is used.")),
        kindOf(json) === "Question" && group(tr("Appears right after"), entityChips({ get: () => json.after, set: next => { if (next === undefined) delete json.after; else json.after = next; context.changed(); } }, "dialogues", { isAlwaysList: true, add: tr("Dialogue") }), tr("Empty: it is on the main list of questions."))));

    const draw = () => fill(host,
        words(),
        rules("when", tr("Requirements (before)"), tr("The dialogue is seen only when all of them are met."), tr("None: the dialogue is available right away.")),
        rules("do", tr("Actions (after)"), tr("What happens when this dialogue is held."), tr("None: it is an ordinary conversation."), ["startMission", "finishMission", "give"]),
        kindOf(json) !== "Farewell" && answers(),
        more());
    draw();
    return host;
}
