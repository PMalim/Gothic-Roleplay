// Effects of items (items.json) and of the action "effects". Kinds and their fields come from the schema of the game.
import { fill, h } from "../dom.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";
import { objectForm } from "./schema.js";

const words = {
    health: [tr("Health"), tr("Heals or hurts, in points or percent.")],
    mana: [tr("Mana"), tr("Gives or takes mana.")],
    stamina: [tr("Stamina"), tr("Gives back strength for gathering and work, or takes it.")],
    raise: [tr("Raise an attribute for good"), tr("E.g. strength +1 after eating.")],
    bonus: [tr("Turn on a bonus"), tr("A temporary bonus or weakness from the 'Bonuses' tab.")],
    cure: [tr("Remove a weakness"), tr("A chosen one or all harmful ones.")],
    give: [tr("Give an item"), tr("E.g. an empty bottle after drinking.")],
    recipe: [tr("Teach a recipe"), tr("The player remembers it for good.")],
    message: [tr("Message"), tr("Text for the player.")],
    visual: [tr("Visual effect"), tr("E.g. SPELLFX_HEAL.")],
    sound: [tr("Sound"), tr("Heard next to the player.")],
};

export function effectsEditor(value, context) {
    const host = h("div", { class: "rows" });
    const effects = [...(value.get() ?? [])];
    const kinds = context.catalog.schema.$defs.ItemEffect["x-kinds"];
    const store = () => value.set(effects.length > 0 ? [...effects] : undefined);
    const add = h("button", { type: "button", class: "small", "aria-haspopup": "listbox", onclick: () => openFlyout(add, Object.keys(kinds).map(id => ({ id, name: words[id]?.[0] ?? id, help: words[id]?.[1] })), {
        placeholder: tr("What should happen?"),
        choose: type => {
            effects.push({ type });
            store();
            draw();
            [...host.children].at(-2).querySelector(".value :is(input, button)")?.focus();
        },
    }) }, icon("add"), tr("Add an effect"));

    const draw = () => fill(host, effects.map((effect, index) => {
        const [title, help] = words[effect.type] ?? [effect.type];
        return h("div", { class: "rule", role: "group", "aria-label": title },
            h("div", { class: "what" }, title, help && h("div", { class: "hint" }, help)),
            h("div", { class: "value" }, kinds[effect.type] ? objectForm(kinds[effect.type], effect, { ...context, changed: store }, { showsAll: true }) : JSON.stringify(effect)),
            h("button", { type: "button", class: "quiet icon-only", "aria-label": tr`Remove: ${title}`, onclick: () => { effects.splice(index, 1); store(); draw(); } }, icon("close")));
    }), h("div", {}, add));

    draw();
    return host;
}
