// The tab "Missions and knowledge": missions, recipes and what the world remembers about the player.
import { h } from "../dom.js";
import { bind } from "../form/binding.js";
import { entityInput } from "../form/entity.js";
import { nameIn } from "../npc/catalog.js";
import { when } from "../words.js";
import { columns, nothing, numberField, section, table } from "./sheet.js";

const MOST = 1000000;

export function knowledgeTab(player, change) {
    return columns([missions(player, change), recipes(player, change)], [memory(player, change)]);
}

/** A list to choose from; the choice is sent at once. */
function adding(source, empty, taken, send) {
    const added = {};
    return entityInput(bind(added, "id", () => { if (added.id) send(added.id); }), source, { empty, taken: () => taken });
}

function missions(player, change) {
    return section(tr("Missions"),
        adding("missions", tr("Give a mission"), player.missions.map(mission => mission.id), mission => change("startMission", { mission })),
        player.missions.length === 0 ? nothing(tr("None.")) : table([tr("Mission"), tr("State"), ""], player.missions.map(mission => h("tr", {},
            h("td", {}, mission.title, h("div", { class: "hint mono" }, mission.id)),
            h("td", { class: mission.isDone ? "good" : "muted" }, mission.isDone ? tr("finished") : tr("in progress")),
            h("td", {}, h("div", { class: "row tight" },
                !mission.isDone && h("button", { class: "small", title: tr("Without the reward"), onclick: () => change("finishMission", { mission: mission.id }) }, tr("Finish")),
                h("button", { class: "small", onclick: () => change("forgetMission", { mission: mission.id }) }, tr("Clear"))))))));
}

function recipes(player, change) {
    return section(tr("Recipes"),
        adding("recipes", tr("Teach a recipe"), player.recipes, recipe => change("learn", { recipe })),
        player.recipes.length === 0 ? nothing(tr("None known.")) : table([tr("Recipe"), ""], player.recipes.map(recipe => h("tr", {},
            h("td", {}, nameIn("recipes", recipe) || recipe, h("div", { class: "hint mono" }, recipe)),
            h("td", {}, h("button", { class: "small", onclick: () => change("unlearn", { recipe }) }, tr("Forget")))))));
}

function memory(player, change) {
    return section(tr("What the world remembers about them"),
        nothing(tr("Numbers used by dialogues, missions and everyday life. For experts.")),
        adding("facts", tr("Add a fact"), player.memory.map(entry => entry.fact), fact => change("fact", { fact, value: 1 })),
        player.memory.length === 0 ? nothing(tr("Nothing.")) : table([tr("Fact"), tr("Value"), tr("Changed"), ""], player.memory.map(entry => h("tr", {},
            h("td", { class: "mono breaking" }, entry.fact),
            h("td", {}, numberField(entry.fact, entry.value, value => change("fact", { fact: entry.fact, value }), { min: -MOST, max: MOST })),
            h("td", { class: "hint" }, when(entry.changedAt)),
            h("td", {}, h("button", { class: "small", onclick: () => change("forgetFact", { fact: entry.fact }) }, tr("Forget")))))));
}
