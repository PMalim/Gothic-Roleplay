// A new dialogue: first with whom, then the first words. The rest is seen in the form.
import { dialog, field, h } from "../dom.js";
import { ID_PATTERN, codeFrom, freeCode, plainCode } from "../content/ids.js";
import { nameIn } from "../npc/catalog.js";
import { kindOf, ownersOf, whoText } from "./book.js";

export const shortName = owner => plainCode((nameIn("speakers", owner) || owner).split(",")[0].split(":").at(-1));

/** preset: what is known already, e.g. { who, after, do }. Returns { id, json } or null. */
export async function askDialogue(preset, entries) {
    const owners = ownersOf(entries, { json: preset });
    const kind = kindOf(preset);
    const prefix = owners.length === 1 ? shortName(owners[0]) + "_" : "";
    const suggested = words => freeCode(entries.map(entry => entry.id), codeFrom(prefix + words, "dialogues").slice(0, 44).replace(/_$/, ""));
    const id = h("input", { name: "id", required: true, pattern: ID_PATTERN, value: preset.player ? suggested(preset.player) : "" });
    const player = h("input", { name: "player", required: true, value: preset.player ?? "", placeholder: tr("e.g. Do you need help?"), oninput: () => { id.value = suggested(player.value); } });
    const text = h("textarea", { name: "text", rows: 2, required: !preset.do, value: preset.text ?? "" });
    const values = await dialog(preset.after ? tr("New answer of the player") : tr("New dialogue"), [
        h("p", { class: "muted", style: { margin: 0 } }, tr`With: ${whoText(owners)}`),
        kind === "Question" && field(tr("The player says"), player),
        field(tr("The character answers"), text),
        field("Id", id, tr("Index of the dialogue. Requirements and missions point at it by the index.")),
    ].filter(Boolean), { confirm: tr("Next") });
    if (!values) return null;
    const json = { ...preset, player: values.player?.trim(), text: values.text.trim() || undefined };
    // People ask about most things once; what a mission needs hides by itself.
    if (!json.do && !json.after) json.once = true;
    return { id: values.id.trim(), json: JSON.parse(JSON.stringify(json)) };
}
