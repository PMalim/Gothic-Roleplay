// The window "point at a place on the map". Returns { x, y, z } or null.
import { dialog, fill, h } from "../dom.js";
import { live } from "../live.js";
import { levelsAt, likelyLevel } from "./heights.js";
import { WorldMap, npcMarker, playerMarker } from "./worldMap.js";

export async function pickPlace(title, start = null) {
    let place = start ? { x: start.x, y: start.y, z: start.z } : null;
    const host = h("div", { class: "picking" });
    const side = h("div", {}, h("p", { class: "muted" }, tr("Click a place on the map.")));
    const map = new WorldMap(host, { click: choose });
    const people = live.state?.npcs ?? [];
    map.setMarkers([...people.map(npcMarker), ...(live.state?.players ?? []).map(playerMarker)]);
    if (start) {
        map.goTo(start.x, start.z, 0.09);
        map.stops = [{ x: start.x, z: start.z }];
    }

    async function choose({ x, z }) {
        map.stops = [{ x, z }];
        place = null;
        fill(side, h("p", { class: "muted" }, tr("Checking the height...")));
        const levels = await levelsAt(x, z).catch(() => []);
        if (map.stops[0].x !== x) return;
        if (levels.length === 0) {
            fill(side, h("p", { class: "error" }, tr("There is nothing to stand on here.")));
            return;
        }
        const best = likelyLevel(levels, x, z, people);
        place = { x: Math.round(x), y: best, z: Math.round(z) };
        fill(side,
            h("p", {}, `x ${place.x}, z ${place.z}`),
            h("p", { class: "muted" }, levels.length > 1 ? tr("Several levels, from the highest. The marked one matches the characters nearby.") : tr("One level.")),
            levels.map(level => h("label", {},
                h("input", { type: "radio", name: "level", value: level, checked: level === best, style: { width: "auto" }, onchange: () => { place.y = level; } }),
                tr`height ${level}`)));
    }

    const answer = await dialog(title, h("div", { class: "pick" }, host, side), { confirm: tr("Choose"), wide: true });
    map.close();
    return answer ? place : null;
}
