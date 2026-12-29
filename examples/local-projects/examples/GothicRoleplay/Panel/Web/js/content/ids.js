// Id of a thing: a code with a prefix, as in the game (ITMI_GOLD): plain letters, digits and "_".
export const ID_PATTERN = "[A-Za-z0-9_\\-]+";

/** Section of the content → the beginning of its codes. Professions, prey and the like have names from the game. */
const PREFIXES = {
    animations: "ANI_",
    areas: "AREA_",
    blocks: "NPC_AI_",
    bonuses: "BONUS_",
    callings: "CALLING_",
    communities: "FAC_",
    dialogues: "DIA_",
    factions: "FAC_",
    events: "EVENT_",
    fields: "FIELD_",
    gates: "GATE_",
    gods: "GOD_",
    guilds: "GIL_",
    homes: "HOME_",
    houses: "HOUSE_",
    jobs: "JOB_",
    markets: "MARKET_",
    missions: "MIS_",
    packs: "PACK_",
    patrols: "PATROL_",
    places: "PLACE_",
    raids: "RAID_",
    recipes: "RECIPE_",
    rooms: "ROOM_",
    routines: "NPC_ROUTE_",
    spots: "SPOT_",
    stations: "STATION_",
    visits: "VISIT_",
    wanted: "WANTED_",
};

/** "Dagger for Mirka" → "DAGGER_FOR_MIRKA". */
export const plainCode = name => name.toUpperCase().replaceAll("Ł", "L").normalize("NFD").replace(/[\u0300-\u036f]/g, "").replace(/[^A-Z0-9]+/g, "_").replace(/^_|_$/g, "");

/** In "recipes": "Dagger for Mirka" → "RECIPE_DAGGER_FOR_MIRKA". */
export function codeFrom(name, section) {
    const prefix = PREFIXES[section] ?? "";
    const code = plainCode(name);
    return code === "" || code.startsWith(prefix) ? code : prefix + code;
}

/** AREA_LOBART_FIELD → LOBART_FIELD. */
export const withoutPrefix = (code, section) => code.startsWith(PREFIXES[section] ?? "") ? code.slice((PREFIXES[section] ?? "").length) : code;

/** The code itself, or with the first free number: MIS_WOLVES, MIS_WOLVES_02. */
export function freeCode(list, wanted) {
    const taken = new Set(list.map(id => id.toLowerCase()));
    let code = wanted;
    for (let number = 2; taken.has(code.toLowerCase()); number++) code = `${wanted}_${String(number).padStart(2, "0")}`;
    return code;
}
