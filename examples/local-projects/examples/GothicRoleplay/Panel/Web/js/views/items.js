// The view "Items": all items of the game and what happens after using them, bonuses and animations.
import { loadEntries } from "../content/api.js";
import { deck } from "../content/deck.js";
import { h, options } from "../dom.js";
import { animationSteps, gameName, nameIn, technical } from "../npc/catalog.js";
import { duration } from "../words.js";

const path = "items.json";
export const itemGroups = [
    { title: tr("What happens after use"), fields: ["effects"] },
    { title: tr("Use"), fields: ["name", "animation", "seconds", "cooldown", "cooldownGroup", "reusable", "whileFighting"] },
    { title: tr("Who can use it"), hint: tr("Without attributes everybody can."), fields: ["requires"] },
    { title: tr("Trade"), fields: ["value"] },
];

const lower = object => Object.fromEntries(Object.entries(object).map(([name, value]) => [name[0].toLowerCase() + name.slice(1), value]));

const kinds = {
    MeleeWeapon: tr("Melee weapons"), RangedWeapon: tr("Bows and crossbows"), Ammunition: tr("Ammunition"), Armor: tr("Armours and clothes"), Rune: tr("Runes"), Scroll: tr("Scrolls"), Jewelry: tr("Amulets, rings and belts"),
    Potion: tr("Potions"), Food: tr("Food"), Plant: tr("Plants"), Trophy: tr("Trophies"), Document: tr("Writings and books"), Key: tr("Keys"), Other: tr("Others"),
};
/** The game itself equips them, so "use" does not fit. */
const worn = new Set(["MeleeWeapon", "RangedWeapon", "Ammunition", "Armor", "Rune", "Scroll", "Jewelry"]);
const needs = { title: tr("Who can equip it"), hint: tr("Without attributes everybody can."), fields: ["requires"] };
const nameAndPrice = { title: tr("Name and price"), fields: ["name", "value"] };
const protection = { title: tr("Protection"), hint: tr("It takes this much off a strike, a shot or a spell."), fields: ["protection"] };
const wornGroups = {
    MeleeWeapon: [{ title: tr("Damage"), hint: tr("Strength is added to it."), fields: ["damage", "damageType"] }, needs, nameAndPrice],
    RangedWeapon: [{ title: tr("Damage"), hint: tr("Dexterity is added to it."), fields: ["damage", "damageType"] }, needs, nameAndPrice],
    Ammunition: [nameAndPrice],
    Armor: [protection, needs, nameAndPrice],
    Jewelry: [protection, needs, nameAndPrice],
    Rune: [{ title: tr("Spell"), fields: ["damage", "mana"] }, needs, nameAndPrice],
    Scroll: [{ title: tr("Spell"), fields: ["damage"] }, needs, nameAndPrice],
};
/** Numbers of the game as ready content of the form. */
const statsOf = ({ Kind, Gear }) => ({
    ...(Gear?.Damage && { damage: Gear.Damage }), ...(Gear?.DamageType && { damageType: Gear.DamageType }), ...(Gear?.Mana && { mana: Gear.Mana }),
    ...(["Armor", "Jewelry"].includes(Kind) && { protection: { edge: 0, blunt: 0, point: 0, fire: 0, magic: 0, ...lower(Gear?.Protection ?? {}) } }),
    ...(Object.keys(Gear?.Requires ?? {}).length > 0 && { requires: Gear.Requires }),
});

let known = {};
let shownKind = "";
const infoOf = id => known[id.toUpperCase()] ?? { Name: id, Value: 0, Kind: "Other", Facts: [] };
const kindOf = entry => infoOf(entry.id).Kind ?? "Other";

/** Everything from the game: saving such an entry makes it ours, and removing ours brings back the one from the game. */
async function gameItems() {
    const [all, used] = await Promise.all([loadEntries({ path: "khorinis.json", section: "Items" }), loadEntries({ path: "gothic-items.json", section: "Items" })]);
    known = Object.fromEntries(all.map(entry => [entry.id.toUpperCase(), entry.json]));
    const uses = Object.fromEntries(used.map(entry => [entry.id.toUpperCase(), { ...lower(entry.json), ...(entry.json.Effects && { effects: entry.json.Effects.map(lower) }) }]));
    return all.map(entry => ({ path, id: entry.id, version: "", isBase: true, json: { ...uses[entry.id.toUpperCase()], ...statsOf(entry.json), value: entry.json.Value ?? 0 } }));
}

function kindFilter(entries, redraw) {
    const count = kind => entries.filter(entry => kindOf(entry) === kind).length;
    const select = h("select", { "aria-label": tr("Kind"), onchange: () => { shownKind = select.value; redraw(); } },
        options([["", tr`All (${entries.length})`], ...Object.entries(kinds).map(([kind, title]) => [kind, `${title} (${count(kind)})`])]));
    select.value = shownKind;
    return select;
}

/** The list under the headers of kinds. When nothing matches in the chosen kind, it shows hits from the others. */
function byKind(entries, shown) {
    const inKind = shown.filter(entry => !shownKind || kindOf(entry) === shownKind);
    if (inKind.length > 0 || shown.length === 0) return underKinds(inKind);
    return [{ title: tr`Nothing of the kind '${kinds[shownKind]}'. In the others:` }, ...underKinds(shown)];
}

function underKinds(shown) {
    return Object.entries(kinds).flatMap(([kind, title]) => {
        const things = shown.filter(entry => kindOf(entry) === kind).sort((a, b) => a.id.localeCompare(b.id));
        return things.length ? [{ title: `${title} (${things.length})` }, ...things.map(entry => ({ entry, depth: 0 }))] : [];
    });
}

function gameFacts(entry) {
    const info = infoOf(entry.id);
    return h("section", { class: "block" }, h("header", {}, h("h3", {}, tr("From the game"))), h("dl", { class: "facts" },
        h("dt", {}, tr("Kind")), h("dd", {}, kinds[info.Kind ?? "Other"]),
        h("dt", {}, tr("Price")), h("dd", {}, info.Value > 0 ? tr`${info.Value} gold` : tr("nobody trades it")),
        (info.Facts ?? []).map(fact => { const at = fact.lastIndexOf(": "); return [h("dt", {}, at < 0 ? fact : fact.slice(0, at)), h("dd", {}, at < 0 ? "" : fact.slice(at + 2))]; })));
}

/** The most important number of an equipped item. */
function wornNumber({ json }) {
    const shield = json.protection ? Math.max(...["edge", "blunt", "point", "fire", "magic"].map(name => json.protection[name] ?? 0)) : 0;
    return json.damage ? `damage ${json.damage}` : shield ? `protection ${shield}` : tr("equipped");
}

const whatHappens = entry => worn.has(kindOf(entry)) ? wornNumber(entry) : entry.json.animation ? nameIn("animations", entry.json.animation) : (entry.json.effects ?? []).length ? tr("works at once") : tr("does nothing after use");

/** The instance from the game with its own name in brackets, or the one from the game. */
export const titleOfItem = entry => technical(entry.id, entry.json.name || gameName("items", entry.id));
/** MDS animations the game plays one after another, with the name of the set in brackets. */
export const titleOfAnimation = entry => technical(animationSteps(entry.json) || entry.id, entry.id);

export const items = deck({ title: tr("Items"), base: "items", tabs: [
    {
        id: "all", title: tr("All of them"), path, section: "items", type: "ItemDefinition", readBase: gameItems, filter: kindFilter, rows: byKind,
        groups: entry => worn.has(kindOf(entry)) ? wornGroups[kindOf(entry)] : itemGroups,
        hint: tr("All items from Gothic. Those marked 'from the game' work as in the game, and become ours once a change is saved."),
        nameOf: titleOfItem, subOf: whatHappens, about: gameFacts,
        make: { title: tr("New use"), isPicked: true, isListed: true, source: "items", start: () => ({ effects: [] }) },
    },
    {
        id: "bonuses", title: tr("Bonuses"), path, section: "bonuses", type: "BonusDefinition",
        hint: tr("Temporary bonuses and weaknesses. Turned on by the effect of an item or an action in a conversation."),
        groups: [
            { title: tr("Basics"), fields: ["name", "seconds", "harmful", "stacking", "maxStacks"] },
            { title: tr("What it changes"), fields: ["attributes", "healthPerSecond", "manaPerSecond", "staminaPerSecond", "damageDealt", "damageTaken"] },
            { title: tr("How it looks"), fields: ["overlay", "visual"] },
        ],
        nameOf: entry => entry.json.name, subOf: entry => entry.json.seconds ? (entry.json.seconds < 60 ? entry.json.seconds + " s" : duration(entry.json.seconds)) : "",
        make: { title: tr("New bonus"), start: name => ({ name, seconds: 60 }), rename: (json, name) => ({ ...json, name }) },
    },
    {
        id: "animations", title: tr("Animations"), path, section: "animations", type: "ItemAnimation",
        hint: tr("An animation of use is MDS animations one after another: taking out, activity and putting away. In brackets is the name of the whole set."),
        nameOf: titleOfAnimation, subOf: entry => entry.id,
        make: { title: tr("New animation"), start: () => ({}), rename: json => json },
    },
] });
