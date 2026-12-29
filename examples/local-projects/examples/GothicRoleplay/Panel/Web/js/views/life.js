// The view "Everyday life": work at places, rooms, animals, raids and the rules of hunger, law and brotherhoods.
import { deck } from "../content/deck.js";
import { labelOf } from "../form/labels.js";
import { typed } from "../form/schema.js";
import { nameIn } from "../npc/catalog.js";

const path = "life.json";
const ruleTypes = { levels: "LevelRules", crime: "CrimeRules", hunger: "HungerRules", ailments: "AilmentRules", stable: "StableRules", guilds: "CompanyRules", board: "NoticeRules", service: "ServiceRules", theft: "TheftRules", stalls: "StallRules", cold: "ColdRules", sleep: "SleepRules", weather: "WeatherRules", faith: "FaithRules", livestock: "LivestockRules" };
const titled = title => ({ title, start: name => ({ title: name }), rename: (json, name) => ({ ...json, title: name }) });
const named = (title, start = {}) => ({ title, start: name => ({ name, ...start }), rename: (json, name) => ({ ...json, name }) });

export const life = deck({ title: tr("Everyday life"), base: "life", tabs: [
    {
        id: "jobs", title: tr("Work"), path, section: "jobs", type: "JobSite",
        hint: tr("Places where a player works with a tool after pressing the left Ctrl. The pay waits in the group until a dialogue pays it out."),
        groups: [{ title: tr("Work"), fields: ["title", "hint", "tool", "animation", "seconds", "stamina"] }, { title: tr("Pay and finds"), fields: ["pay", "loot"] }, { title: tr("Places"), fields: ["points", "reach", "rounds", "recoverMinutes", "model"] }],
        nameOf: entry => entry.json.title, subOf: entry => nameIn("items", entry.json.tool), make: titled(tr("New work")),
    },
    {
        id: "spots", title: tr("Places to use"), path, section: "spots", type: "Spot",
        hint: tr("Notice boards, chests, stables, stalls and houses. The player uses them with the left Ctrl."),
        nameOf: entry => entry.json.title, subOf: entry => entry.id, make: titled(tr("New place")),
    },
    {
        id: "rooms", title: tr("Rooms for rent"), path, section: "rooms", type: "RentRoom",
        hint: tr("A bed and a chest for a tenant. A dialogue with the action 'Rent a room' gives it for some time."),
        nameOf: entry => entry.json.name, subOf: entry => entry.id, make: named(tr("New room")),
    },
    {
        id: "beasts", title: tr("Prey"), path, section: "beasts", type: "BeastPrey",
        hint: tr("What an animal leaves and how much experience it gives. The id is a body, e.g. WOLF, or one character, e.g. npc:wolf_old."),
        subOf: entry => (entry.json.loot ?? []).map(loot => nameIn("items", loot.item)).join(", "), make: { title: tr("New prey"), start: () => ({ experience: 10 }), rename: json => json },
    },
    {
        id: "packs", title: tr("Hunting grounds"), path, section: "packs", type: "BeastPack",
        hint: tr("Where animals live and after how many minutes they return."),
        subOf: entry => entry.json.who, make: { title: tr("New hunting ground"), start: () => ({ count: 1 }), rename: json => json },
    },
    {
        id: "raids", title: tr("Raids"), path, section: "raids", type: "Raid",
        hint: tr("Attacks on a farm. When the players do not manage in time, its markets have fewer goods and higher prices for a while. The command /raid <id> starts one at once."),
        groups: [{ title: tr("Raid"), fields: ["name", "community", "who", "place"] }, { title: tr("When"), fields: ["everyHours", "players", "minutes"] }, { title: tr("Messages"), fields: ["startText", "wonText", "lostText"] }, { title: tr("Reward"), fields: ["gold", "experience", "reputation"] }, { title: tr("After a lost raid"), fields: ["shortageHours", "goodsLeft", "prices"] }],
        nameOf: entry => entry.json.name, subOf: entry => nameIn("communities", entry.json.community), make: named(tr("New raid")),
    },
    {
        id: "gates", title: tr("Gates"), path, section: "gates", type: "Gate",
        hint: tr("Guarded passages. A guard turns back whoever does not meet the requirements. Without guards the gate stands open."),
        nameOf: entry => entry.json.title, subOf: entry => entry.id, make: titled(tr("New gate")),
    },
    {
        id: "patrols", title: tr("Rounds of guards"), path, section: "patrols", type: "Patrol",
        hint: tr("Posts visited one after another. A dialogue with the action 'Start a round of the guard' starts them."),
        nameOf: entry => entry.json.title, subOf: entry => (entry.json.posts ?? []).map(post => post.name).join(", "), make: titled(tr("New round")),
    },
    {
        id: "wanted", title: tr("Wanted list"), path, section: "wanted", type: "Wanted",
        hint: tr("Rewards on the notice boards for beasts of a hunting ground."),
        nameOf: entry => entry.json.title, subOf: entry => entry.json.pack, make: titled(tr("New wanted")),
    },
    {
        id: "pockets", title: tr("Pockets"), path, section: "pockets", type: "Pocket",
        hint: tr("What a thief finds in the pocket of a character. The id is the character, e.g. vlk_416_matteo."),
        nameOf: entry => nameIn("npcs", entry.id) || entry.id, subOf: entry => (entry.json.loot ?? []).map(loot => nameIn("items", loot.item)).join(", "), make: { title: tr("New pocket"), start: () => ({ loot: [{ item: "ITMI_GOLD", amount: 10 }] }), rename: json => json },
    },
    {
        id: "houses", title: tr("Houses"), path, section: "houses", type: "House",
        hint: tr("Houses players can buy. The door and the chest are on the tab 'Places to use'."),
        nameOf: entry => entry.json.name, subOf: entry => entry.id, make: named(tr("New house")),
    },
    {
        id: "events", title: tr("Events"), path, section: "events", type: "TownEvent",
        hint: tr("Fairs, hunts and tournaments. The command /event <id> starts one at once."),
        nameOf: entry => entry.json.name, subOf: entry => entry.id, make: named(tr("New event"), { kind: "Hunt" }),
    },
    {
        id: "gods", title: tr("Gods"), path, section: "gods", type: "God",
        hint: tr("Whom players can follow, what faith gives and which statues belong to the god. The gifts are bonuses from the page of items."),
        nameOf: entry => entry.json.name, subOf: entry => entry.json.title, make: named(tr("New god"), { style: "Innos" }),
    },
    {
        id: "rules", title: tr("Rules"), path, section: "rules", isFixed: true, schema: (catalog, entry) => typed(ruleTypes[entry.id]),
        hint: tr("Numbers of levels, hunger, illness, law, theft, cold, weather, brotherhoods, horses and the notice board."),
        nameOf: entry => labelOf("LifeRules", entry.id)[0], subOf: entry => entry.id,
    },
] });
