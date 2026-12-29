// The view "Prologue": the first scene of a new character and what its two answers give.
import { deck } from "../content/deck.js";

const path = "prologue.json";
const named = title => ({ title, start: name => ({ name, player: name }), rename: (json, name) => ({ ...json, name }) });

export const prologue = deck({ title: tr("Prologue"), base: "prologue", tabs: [
    { id: "homes", title: tr("Where from"), path, section: "homes", type: "HomeDefinition", nameOf: entry => entry.json.name, subOf: entry => entry.json.player,
        hint: tr("The first question of the paladin. The answer decides the guild, the reputation, the perks and the place where the game starts."), make: named(tr("New home")) },
    { id: "callings", title: tr("Who"), path, section: "callings", type: "CallingDefinition", nameOf: entry => entry.json.name, subOf: entry => entry.json.player,
        hint: tr("The second question of the paladin. The answer decides the items, the skills and the recipes at the start."), make: named(tr("New calling")) },
    { id: "scene", title: tr("Conversation"), path, section: "scene", type: "PrologueScene", isWhole: true },
] });
