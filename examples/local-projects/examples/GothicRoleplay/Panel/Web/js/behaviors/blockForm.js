// One ready block of behaviour.
import { field, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { choice, textInput } from "../form/controls.js";
import { bodyForm } from "./body.js";
import { KINDS } from "./words.js";

const section = (title, hint, ...content) => h("section", { class: "block" }, h("header", {}, h("h3", {}, title)), hint && h("div", { class: "hint" }, hint), content);

export function blockForm(json, context, { entry }) {
    const users = context.catalog.blockUsers[entry.id] ?? 0;
    const value = key => bind(json, key, context.changed);
    return h("div", { class: "form" },
        users > 0 && h("p", { class: "muted", style: { margin: 0 } }, tr`${users} ${users === 1 ? tr("character(s)") : tr("characters")} use it. The change will work for all of them, except lines they changed themselves.`),
        section(tr("Block"), null, h("div", { class: "fields" }, field(tr("Name"), textInput(value("name"))), field(tr("Kind"), choice(value("kind"), KINDS)),
            h("label", { class: "field wide" }, h("span", { class: "label" }, tr("What it does then")), textInput(value("about"), { isLong: true })))),
        section(tr("Behaviour"), null, bodyForm(json, context)));
}
