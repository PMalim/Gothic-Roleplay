// What everybody of one profession says.
import { field, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { textInput } from "../form/controls.js";
import { parametersForm } from "./parameters.js";

/** Lines the everyday blocks ask for; a new profession starts with them empty. */
export const PROFESSION_LINES = ["alarmLines", "fightLines", "talkLines", "friendLines", "coldLines", "refuseLines", "shunLines", "warnLines", "greetLines", "greetGesture", "chat"];

export function professionForm(json, context, { entry }) {
    const users = context.catalog.professionUsers[entry.id] ?? 0;
    return h("div", { class: "form" },
        h("p", { class: "muted", style: { margin: 0 } }, tr`Characters with this profession: ${users}. They say these lines, except those who have their own on the 'Behaviours' tab.`),
        h("section", { class: "block" }, h("header", {}, h("h3", {}, entry.id)), field(tr("Name"), textInput(bind(json, "name", context.changed)))),
        h("section", { class: "block" }, h("header", {}, h("h3", {}, tr("Lines"))), parametersForm(json, PROFESSION_LINES, context.changed)));
}
