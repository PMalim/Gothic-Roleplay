// Dictionaries from the server: schema of fields, requirements, actions, items, factions. Lists to choose from come from
// here.
import { get } from "../api.js";
import { live, onLive } from "../live.js";

let catalog = null;
let loading = null;
// Names of people come with the first live state; without it the lists would show bare keys.
const people = new Promise(resolve => onLive(({ state }) => { if (state) resolve(); }));
const patience = () => new Promise(resolve => setTimeout(resolve, 4000));

export function loadCatalog(isFresh = false) {
    if (catalog && !isFresh) return Promise.resolve(catalog);
    loading ??= Promise.all([get("catalog"), Promise.race([people, patience()])]).then(([loaded]) => {
        catalog = loaded;
        return catalog;
    }).finally(() => { loading = null; });
    return loading;
}

/** The game loads saved things after a moment and only then knows their names. */
export function refreshCatalogSoon() {
    setTimeout(() => loadCatalog(true).catch(() => {}), 1500);
}

/** Characters that are not in the world until somebody summons them. */
export const waiting = () => catalog?.waiting ?? [];
/** An object, pose, move or item of a routine: the name from the game with ours in brackets. */
export const thingName = id => nameIn("things", id) || id;

const npcs = () => Object.fromEntries([...catalog.waiting, ...(live.state?.npcs ?? [])].map(npc => [npc.key, npc.label ? `${npc.name}, ${npc.label}` : npc.name]));
const factions = () => Object.fromEntries(catalog.factions.map(faction => [faction.id, catalog.communities[faction.community] ? `${faction.id}, ${catalog.communities[faction.community]}` : faction.id]));

/** Names of animations from the game in order, e.g. "T_POTIONFAST_STAND_2_S0 → T_POTIONFAST_S0_2_STAND". */
export const animationSteps = ({ start = [], loop, end = [] }) => [...start, loop, ...end].map(step => step?.ani).filter(Boolean).join(" → ");
/** The name from the game, with ours only in brackets. */
export const technical = (id, name) => name && name !== id ? `${id} (${name})` : id;
const inGame = names => Object.fromEntries(Object.entries(names).map(([id, name]) => [id, technical(id, name)]));
const mapped = (things, write) => Object.fromEntries(Object.entries(things).map(([id, thing]) => [id, write(thing, id)]));

const sources = {
    npcs, factions,
    items: () => inGame(catalog.items), instances: () => inGame(catalog.instances),
    objects: () => inGame(catalog.objects), poses: () => inGame(catalog.poses), moves: () => inGame(catalog.moves),
    animations: () => mapped(catalog.animations, (animation, id) => technical(animationSteps(animation) || id, id)),
    stations: () => mapped(catalog.stations, station => technical(station.schemes.join(", "), station.name)),
    /** With whom a dialogue is: one character or a whole group. */
    speakers: () => ({
        ...Object.fromEntries(Object.entries(catalog.professions).map(([id, name]) => [id, tr`Every: ${name}`])),
        ...Object.fromEntries(Object.entries(factions()).map(([id, name]) => [id, tr`Faction: ${name}`])),
        ...Object.fromEntries(Object.entries(catalog.communities).map(([id, name]) => [id, tr`Group: ${name}`])),
        ...npcs(),
    }),
    /** Everything a character can use in a routine. */
    things: () => inGame({ ...catalog.items, ...catalog.moves, ...catalog.poses, ...catalog.objects }),
    /** Whom to defeat: a character, everybody of a profession or a whole faction. */
    targets: () => ({ ...Object.fromEntries(Object.entries(catalog.professions).map(([id, name]) => [id, tr`Every: ${name}`])), ...factions(), ...npcs() }),
    relationSides: () => ({ player: tr("players"), ...factions() }),
    attitudes: () => ({ friend: tr("friendly"), neutral: tr("neutral"), cold: tr("distrustful") }),
    attributes: () => ({ MaxHealth: tr("Max. health"), MaxMana: tr("Max. mana"), Strength: tr("Strength"), Dexterity: tr("Dexterity"), OneHanded: tr("One-handed weapon"), TwoHanded: tr("Two-handed weapon"), Bow: tr("Bow"), Crossbow: tr("Crossbow"), MagicLevel: tr("Circle of magic") }),
    stats: () => ({ maxHealth: tr("Max. health"), maxMana: tr("Max. mana"), strength: tr("Strength"), dexterity: tr("Dexterity"), oneHanded: tr("One-handed weapon"), twoHanded: tr("Two-handed weapon"), bow: tr("Bow"), crossbow: tr("Crossbow"), magicLevel: tr("Circle of magic") }),
};

/** Something not on the list can be typed here too, because a new name is made by using it. */
const open = new Set(["none", "facts", "npcs", "targets", "placeKinds", "instances", "poses", "moves"]);
export const isOpen = source => open.has(source);

const namesOf = source => (catalog && (sources[source]?.() ?? catalog[source])) || {};

export const entriesOf = source => Object.entries(namesOf(source)).map(([id, name]) => ({ id, name: name || id }))
    .sort((a, b) => a.name.localeCompare(b.name, document.documentElement.lang));

/** The id to show next to the name; empty when the name already contains it. */
export const idBeside = (name, id) => name && !name.includes(id) ? id : "";

export function nameIn(source, id) {
    const names = namesOf(source);
    if (names[id]) return names[id];
    // The files are read without looking at the case of letters.
    const same = Object.keys(names).find(name => name.toLowerCase() === String(id).toLowerCase());
    if (same) return names[same];
    // The beginning of a key is enough to point at a person.
    return ["npcs", "targets", "speakers"].includes(source) ? Object.entries(names).find(([key]) => key.startsWith(id + ":") || key.startsWith(id + "#"))?.[1] ?? "" : "";
}

/** Only the name from the game, without the id. */
export const gameName = (source, id) => catalog?.[source]?.[id] ?? catalog?.[source]?.[String(id).toUpperCase()] ?? "";
