// Reading and saving single things: a mission, a recipe, an item, a guild.
import { get, post } from "../api.js";
import { refreshCatalogSoon } from "../npc/catalog.js";

/** source: { path, section }. Rzecz to { path, id, json, version }. */
export async function loadEntries({ path, section }) {
    return (await get("content", { path, section })).entries;
}

/** json null removes. Returns the thing with its new version and remarks of the game. */
export async function saveEntry(entry, section, newId, json) {
    const saved = await post("content", { path: entry.path, section, id: entry.version === "" ? "" : entry.id, newId, version: entry.version, json });
    refreshCatalogSoon();
    return { entry: { ...entry, id: newId, json, version: saved.version, isBase: false }, notes: saved.notes };
}
