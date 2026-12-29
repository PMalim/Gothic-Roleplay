// Objects of the world (MDS): what stands nearest to the place of a routine, and choosing from a list.
import { h } from "../dom.js";
import { technical } from "./catalog.js";
import { openFlyout } from "../ui/flyout.js";
import { icon } from "../ui/icons.js";

/** Further away the character does not find the object. */
const REACH = 10;

const hasPlace = place => Number.isFinite(place?.x) && Number.isFinite(place?.z);
const metersTo = (place, object) => Math.hypot(object.x - place.x, object.y - (place.y ?? object.y), object.z - place.z) / 100;
export const inMeters = meters => `${meters.toLocaleString(document.documentElement.lang, { maximumFractionDigits: meters < 10 ? 1 : 0 })} m`;

/** The nearest object of this kind: { model, x, y, z, meters, isNear } or null. */
export function nearestObject(catalog, scheme, place) {
    if (!hasPlace(place)) return null;
    let best = null;
    for (const object of catalog.objectPlaces) {
        if (object.scheme !== scheme) continue;
        const meters = metersTo(place, object);
        if (!best || meters < best.meters) best = { ...object, meters, isNear: meters <= REACH };
    }
    return best;
}

/** Without a place (a ready routine) the list goes by names; with one, first what stands nearby. */
function objectEntries(catalog, place) {
    const byName = Object.entries(catalog.objects).map(([id, name]) => ({ id, name: technical(id, name), side: "" })).sort((a, b) => a.name.localeCompare(b.name, document.documentElement.lang));
    if (!hasPlace(place)) return byName;
    return byName.map(entry => ({ entry, near: nearestObject(catalog, entry.id, place) }))
        .sort((a, b) => (a.near?.meters ?? Infinity) - (b.near?.meters ?? Infinity))
        .map(({ entry, near }) => ({
            ...entry,
            group: near?.isNear ? tr("Stands next to it") : tr("Too far from this place"),
            help: near ? tr`${near.model}, ${inMeters(near.meters)} from here` : tr("There is no such object in Khorinis."),
        }));
}

/** place(): the place distances are counted from. */
export function objectInput(value, catalog, place, picked) {
    const title = h("span", { class: "title" });
    const button = h("button", { type: "button", class: "combo", "aria-haspopup": "listbox", onclick: () => openFlyout(button, objectEntries(catalog, place()), {
        isBig: true, placeholder: tr("Search an object"), chosen: () => new Set([value.get()]),
        choose: chosen => { value.set(chosen); draw(); picked(); },
    }) }, title, icon("down"));

    function draw() {
        const current = value.get();
        title.textContent = current ? technical(current, catalog.objects[current]) : tr("Choose an object...");
        title.classList.toggle("muted", !current);
        button.toggleAttribute("data-missing", !current);
    }

    draw();
    return button;
}

/** Which object exactly will be used. show(object): shows it on the map; null when there is no map next to it. */
export function objectNote(catalog, scheme, place, show) {
    if (!scheme || !hasPlace(place)) return null;
    const near = nearestObject(catalog, scheme, place);
    if (!near) return h("div", { class: "hint error" }, tr("There is no such object in Khorinis."));
    const where = show && h("button", { type: "button", class: "small quiet", onclick: () => show(near) }, tr("Show on the map"));
    return h("div", { class: "hint note" + (near.isNear ? "" : " error") },
        h("span", {}, near.isNear ? tr`${near.model}, ${inMeters(near.meters)} from this place` : tr`The nearest one (${near.model}) is ${inMeters(near.meters)} from here, too far. Change the place or the object.`), where);
}
