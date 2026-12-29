// Jedna misja. Cele i nagrody to listy: typ, rzecz i ile.
import { h } from "../dom.js";
import { objectForm, typed } from "../form/schema.js";
import { missionFlow } from "./flow.js";
import { GOALS, partsEditor, REWARDS } from "./parts.js";

const TYPE = typed("MissionDefinition");
const section = (title, hint, ...content) => h("section", { class: "block" }, h("header", {}, h("h3", {}, title)), hint && h("div", { class: "hint" }, hint), content);

export function missionForm(json, context, tools) {
    const reward = json.reward ?? {};
    const rewardContext = { ...context, changed: () => {
        if (Object.values(reward).some(value => value !== undefined)) json.reward = reward;
        else delete json.reward;
        context.changed();
    } };
    return h("div", { class: "form" },
        section(tr("Mission"), tr("The player sees the description in the journal (key L)."), objectForm(TYPE, json, context, { only: ["title", "journal", "journalDone"] })),
        section(tr("What has to be done"), tr("Everything on the list at once. One goal is enough."), partsEditor(GOALS, json, context, { add: tr("Add a goal"), placeholder: tr("What should the player do?") })),
        section(tr("Hidden things"), tr("They lie in the world only for the player with this mission. Ask for the same item in what has to be done."), objectForm(TYPE, json, context, { only: ["finds"], hiddenLabel: tr("Hidden things") })),
        section(tr("Reward"), null, partsEditor(REWARDS, reward, rewardContext, { add: tr("Add a reward"), placeholder: tr("What will the player get?"), empty: tr("No reward.") })),
        section(tr("How many times it can be done"), null, objectForm(TYPE, json, context, { only: ["repeat"], hiddenLabel: tr("Repeating") })),
        h("div", { class: "mission-flow" }, section(tr("Course of the mission"), tr("From the dialogue that gives it to what it opens. It follows from the requirements and actions of dialogues; click a card to change it."), missionFlow(tools.entry, context.catalog, tools))));
}
