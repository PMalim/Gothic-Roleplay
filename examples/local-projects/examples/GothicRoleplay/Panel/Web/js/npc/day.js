// The routine of a character: where it is at what hour and what it uses there.
import { fill, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { numberInput } from "../form/controls.js";
import { WorldMap } from "../map/worldMap.js";
import { pickPlace } from "../map/pick.js";
import { icon } from "../ui/icons.js";
import { dayEntries } from "./dayEntries.js";
import { gapsIn } from "./hours.js";
import { routineBar } from "./routine.js";

export function dayEditor(day, { catalog, changed }) {
    const notes = h("div");
    const mapHost = h("div", { style: { height: "20rem" } });
    const map = new WorldMap(mapHost);

    function store() {
        changed();
        showStops();
    }

    function showStops() {
        map.stops = day.filter(task => Number.isFinite(task.x)).map(task => ({ x: task.x, z: task.z, text: `${task.from}–${task.to}` }));
        fill(notes, gapsIn(day).map(text => h("p", { class: "muted" }, text)));
    }

    function placeOf(task, redraw) {
        const pick = async () => {
            const place = await pickPlace(tr`Where from ${task.from}?`, Number.isFinite(task.x) ? task : null);
            if (!place) return;
            Object.assign(task, place);
            redraw();
            map.goTo(place.x, place.z);
        };
        return h("div", { class: "row end" }, [["x", "x"], ["y", tr("height")], ["z", "z"], ["angle", tr("direction")]].map(([key, label]) =>
            h("label", { class: "field grow" }, h("span", { class: "label" }, label), numberInput(bind(task, key, store)))),
            h("button", { type: "button", onclick: pick }, icon("pin"), tr("Place on the map")));
    }

    const show = object => {
        map.stops = [...map.stops.filter(stop => !stop.isObject), { x: object.x, z: object.z, text: object.model, isObject: true }];
        map.goTo(object.x, object.z, 0.12);
        mapHost.scrollIntoView({ block: "nearest" });
    };
    const entries = dayEntries(day, { catalog, store, placeOf, show });
    showStops();
    if (Number.isFinite(day[0]?.x)) map.goTo(day[0].x, day[0].z, 0.06);
    return { element: h("div", { class: "form" }, routineBar(day, catalog, () => { store(); entries.draw(); }), mapHost, notes, entries.element), close: () => map.close() };
}
