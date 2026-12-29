// What the diary of a character calls things, and how to say it.
import { gameName, nameIn, technical } from "../npc/catalog.js";

const item = id => technical(id, gameName("items", id));
const person = id => nameIn("npcs", id) || id;
const community = id => nameIn("communities", id) || id;
const mission = id => nameIn("missions", id) || id;
const recipe = id => nameIn("recipes", id) || id;
const god = id => nameIn("gods", id) || id;
const plain = id => id;
const window = id => ({ board: tr("notice board"), notice: tr("notice board"), chest: tr("own chest"), letters: tr("post"), letter: tr("post"), company: tr("brotherhood"), stable: tr("stable") })[id] ?? id;

/** Kind → [its name, the name of the thing it concerns, how the change is shown]. */
export const kinds = {
    item: [tr("Item"), item, "amount"],
    reputation: [tr("Reputation"), community, "value"],
    affinity: [tr("Affinity"), person, "value"],
    vendetta: [tr("Revenge"), community, "switch"],
    "mission-started": [tr("Mission taken"), mission],
    "mission-finished": [tr("Mission finished"), mission],
    "mission-dropped": [tr("Mission cleared"), mission],
    recipe: [tr("Recipe"), recipe, "switch"],
    attribute: [tr("Attribute"), id => nameIn("attributes", id) || id, "value"],
    guild: [tr("Guild"), id => nameIn("guilds", id) || id],
    experience: [tr("Experience"), plain, "value"],
    points: [tr("Learning points"), plain, "value"],
    wage: [tr("Pay waiting"), community, "value"],
    fine: [tr("Fine"), community, "value"],
    horse: [tr("Own horse"), person, "switch"],
    faith: [tr("Faith"), god, "value"],
    room: [tr("Rented room"), id => nameIn("rooms", id) || id],
    death: [tr("Death"), plain],
    fact: [tr("Fact"), plain, "value"],
};

/** Groups of kinds for the filter. */
export const filters = [
    ["", tr("Everything")],
    ["item", tr("Items")],
    ["reputation,affinity,vendetta,guild", tr("Relations")],
    ["mission-started,mission-finished,mission-dropped", tr("Missions")],
    ["experience,points,attribute,recipe", tr("Growth")],
    ["wage,fine,horse,room,faith,death", tr("Life")],
    ["fact", tr("Facts")],
];

/** Source → [its name, the name of the detail]. */
const sources = {
    start: [tr("things to start with"), plain],
    ground: [tr("picked up from the ground"), plain],
    field: [tr("from a field"), id => nameIn("fields", id) || id],
    player: [tr("from a player"), plain],
    prey: [tr("hunting"), person],
    mission: [tr("mission"), mission],
    dialogue: [tr("dialogue"), id => nameIn("dialogues", id) || id],
    market: [tr("market"), id => nameIn("markets", id) || id],
    craft: [tr("crafting"), item],
    use: [tr("use"), item],
    job: [tr("work"), plain],
    window: [tr("place"), window],
    shrine: [tr("shrine"), god],
    letter: [tr("letter from"), plain],
    raid: [tr("raid"), plain],
    beasts: [tr("beasts"), id => nameIn("visits", id) || id],
    crime: [tr("crime seen by"), person],
    jail: [tr("cell"), plain],
    drop: [tr("thrown away"), plain],
    shot: [tr("shot"), plain],
    talk: [tr("talk with"), person],
    hit: [tr("hit"), person],
    kill: [tr("killed"), person],
    command: [tr("command"), plain],
    panel: [tr("administrator in the panel"), plain],
};

export function sourceText(source, detail) {
    if (!source) return tr("unknown");
    const [name, describe] = sources[source] ?? [source, plain];
    return detail ? `${name}: ${describe(detail)}` : name;
}

export const signed = value => value > 0 ? `+${value}` : String(value);
