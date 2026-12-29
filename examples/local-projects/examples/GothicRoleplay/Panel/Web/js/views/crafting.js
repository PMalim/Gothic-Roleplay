// The view "Crafting": recipes, stations and items that teach recipes.
import { deck } from "../content/deck.js";
import { h } from "../dom.js";
import { nameIn, technical } from "../npc/catalog.js";
import { itemGroups, titleOfAnimation, titleOfItem } from "./items.js";

const path = "crafting.json";
const list = names => names.map(id => nameIn("recipes", id) || id).join(", ");

export const crafting = deck({ title: tr("Crafting"), base: "crafting", tabs: [
    {
        id: "recipes", title: tr("Recipes"), path, section: "recipes", type: "RecipeDefinition",
        hint: tr("Choose a recipe or add a new one. The player must learn it first: from an item (the 'Learning' tab) or from a conversation with the action 'Teach a recipe'."),
        groups: [{ title: tr("Product"), fields: ["name", "item", "amount"] }, { title: tr("How"), fields: ["station", "seconds", "needs"] }, { title: tr("Who can do it"), hint: tr("Without attributes everybody who knows the recipe can do it."), fields: ["requires"] }],
        nameOf: entry => entry.json.name, subOf: entry => nameIn("stations", entry.json.station),
        make: { title: tr("New recipe"), start: name => ({ name, seconds: 5 }), rename: (json, name) => ({ ...json, name }) },
    },
    {
        id: "learning", title: tr("Learning"), path, section: "items", type: "ItemDefinition", groups: itemGroups,
        hint: tr("Items after reading which the player knows a recipe. It must be an item from the game, but you can give it your own name."),
        nameOf: titleOfItem, subOf: entry => list((entry.json.effects ?? []).flatMap(effect => effect.recipes ?? [])),
        make: { title: tr("New item with a recipe"), isPicked: true, source: "items", start: () => ({ name: "", animation: "ANI_READ", effects: [{ type: "recipe", recipes: [] }] }) },
    },
    {
        id: "stations", title: tr("Stations"), path, section: "stations", type: "StationDefinition",
        hint: tr("A station joins models from the game (e.g. every anvil in Khorinis) with recipes."),
        groups: [{ title: tr("Station"), fields: ["name", "schemes"] }, { title: tr("Work"), fields: ["animation", "tool"] }],
        nameOf: entry => technical((entry.json.schemes ?? []).join(", ") || entry.id, entry.json.name), subOf: entry => nameIn("animations", entry.json.animation),
        make: { title: tr("New station"), start: name => ({ name, schemes: [] }), rename: (json, name) => ({ ...json, name }) },
        about: () => h("p", { class: "muted", style: { margin: 0 } }, tr("Where the stations stand is known from the game files (the command /khorinis map).")),
    },
    {
        id: "animations", title: tr("Work animations"), path, section: "animations", type: "ItemAnimation",
        hint: tr("MDS animations one after another: taking out, activity and putting away. In brackets is the name of the whole set."),
        nameOf: titleOfAnimation, subOf: entry => entry.id,
        make: { title: tr("New animation"), start: () => ({}), rename: json => json },
    },
] });
