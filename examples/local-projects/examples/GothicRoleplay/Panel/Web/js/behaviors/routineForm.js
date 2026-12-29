// A ready routine: hours and steps. Places are chosen in the sheet of a character.
import { field, fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { textInput } from "../form/controls.js";
import { dayEntries } from "../npc/dayEntries.js";
import { gapsIn } from "../npc/hours.js";

export function routineForm(json, { catalog, changed }) {
    const notes = h("div");
    json.day ??= [];
    const showGaps = () => fill(notes, gapsIn(json.day).map(text => h("p", { class: "muted", style: { margin: 0 } }, text)));
    const entries = dayEntries(json.day, { catalog, store: () => { changed(); showGaps(); } });
    showGaps();
    return h("div", { class: "form" }, h("section", { class: "block" }, h("header", {}, h("h3", {}, tr("Routine"))), field(tr("Name"), textInput(bind(json, "name", changed))), notes, entries.element));
}
