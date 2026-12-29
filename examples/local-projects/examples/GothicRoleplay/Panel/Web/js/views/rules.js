// The view "Rules of the world": guilds, communities, relations and settings from settings.json.
import { deck } from "../content/deck.js";
import { nameIn } from "../npc/catalog.js";

const path = "settings.json";
const part = name => catalog => catalog.schema.$defs.Settings.properties[name];

export const rules = deck({ title: tr("Rules of the world"), base: "rules", tabs: [
    {
        id: "general", title: tr("General"), path, section: "", type: "Settings", isWhole: true,
        groups: [
            { title: tr("Player"), fields: ["spawn", "defaultGuild", "startItems"] },
            { title: tr("Day and night"), fields: ["startTime", "nightFrom", "nightTo"] },
            { title: tr("Fight and memory"), fields: ["permanentDeath", "attackersAtOnce", "respawnSeconds", "fightSeconds", "fightRadius", "provokeRadius", "alarmRadius", "helpersAtOnce", "chaseRadius", "chaseSeconds", "chaseRestSeconds", "grudgeHours", "murderHours"] },
            { title: tr("Conversations"), fields: ["speech", "speechRadius", "smallTalk"] },
            { title: "NPC", hint: tr("The more often they think, the more work the server has."), fields: ["sightRadius", "walkSpeed", "runSpeed", "unstickSeconds", "thinkSeconds", "farRadius", "farSlowdown"] },
        ],
    },
    {
        id: "guilds", title: tr("Guilds"), path, section: "guilds", type: "GuildDef", nameOf: entry => entry.json.label,
        hint: tr("Guilds of players and how factions treat them."),
        make: { title: tr("New guild"), start: label => ({ label, attitudes: {} }), rename: (json, label) => ({ ...json, label }) },
    },
    {
        id: "groups", title: tr("Farms and cities"), path, section: "communities", type: "CommunityDef", nameOf: entry => entry.json.label, subOf: entry => entry.json.kind,
        hint: tr("Farms, cities and camps. The player has one reputation with each whole group."),
        make: { title: tr("New group"), start: label => ({ label, kind: "camp", factions: [] }), rename: (json, label) => ({ ...json, label }) },
    },
    {
        id: "factions", title: tr("Factions"), path, section: "factions", schema: catalog => part("factions")(catalog).additionalProperties,
        hint: tr("Who likes, attacks or fears whom. No entry means indifference."), subOf: entry => nameIn("factions", entry.id).split(", ")[1] ?? "",
        make: { title: tr("New faction"), start: () => ({ player: "neutral" }), rename: json => json },
    },
    { id: "relations", title: tr("Relations"), path, section: "relations", type: "RelationRules", isWhole: true },
    { id: "greetings", title: tr("Greetings"), path, section: "greetings", type: "GreetingRules", isWhole: true },
    { id: "rescue", title: tr("Help for the unconscious"), path, section: "rescue", type: "RescueRules", isWhole: true, hint: tr("When characters bring unconscious players round.") },
    { id: "stamina", title: tr("Stamina"), path, section: "stamina", type: "StaminaRules", isWhole: true },
    { id: "bed", title: tr("Beds"), path, section: "bed", type: "BedRules", isWhole: true },
] });
