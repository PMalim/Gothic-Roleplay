// The diagram: cards of dialogues and missions with arrows between them. A click on a card opens it for editing.
import { badgesOf } from "../dialogues/links.js";
import { kindOf, linesOf, ownersOf, titleOf, whoText } from "../dialogues/book.js";
import { h } from "../dom.js";
import { rulesText } from "../form/ruleText.js";
import { goalsText, rewardText, titleOfMission } from "../missions/book.js";
import { isMission } from "./graph.js";
import { layoutOf, NODE } from "./layout.js";

const NS = "http://www.w3.org/2000/svg";
const LEGEND = [["next", tr("answer right after")], ["needs", tr("unlocks")], ["mission", tr("course of the mission")], ["hides", tr("hides")]];
/** A wide diagram shrinks to fit, but only to a readable size. */
const SMALLEST = 0.8;
/** The margin around the diagram, the same as in story.css. */
const PADDING = 16;
let pictures = 0;

function svg(tag, attributes, ...children) {
    const element = document.createElementNS(NS, tag);
    for (const [name, value] of Object.entries(attributes)) element.setAttribute(name, value);
    element.append(...children);
    return element;
}

/** From the bottom of the cause to the top of the effect, straight past the cards on the way. */
function wayOf(from, to, bends) {
    let [x, y] = [from.x + NODE.width / 2, from.y + NODE.height];
    let way = `M${x} ${y}`;
    const curveTo = (nextX, nextY) => {
        const bend = Math.max(18, Math.abs(nextY - y) / 2);
        way += `C${x} ${y + bend} ${nextX} ${nextY - bend} ${nextX} ${nextY}`;
        [x, y] = [nextX, nextY];
    };
    for (const spot of bends) {
        curveTo(spot.x, spot.y);
        way += `V${y += NODE.height}`;
    }
    curveTo(to.x + NODE.width / 2, to.y - 3);
    return way;
}

const arrow = (edge, { at, bends }, picture) => svg("path", {
    class: "edge " + edge.kind, d: wayOf(at.get(edge.from), at.get(edge.to), bends.get(edge) ?? []), "marker-end": `url(#arrow-${picture}-${edge.kind})`, "data-from": edge.from, "data-to": edge.to,
});

function missionCard({ key, entry }) {
    const isDone = key.startsWith("e:");
    return { top: isDone ? tr("Mission finished") : tr("Mission in progress"), title: titleOfMission(entry), about: isDone ? tr("Reward: ") + rewardText(entry.json) : goalsText(entry.json), marks: [] };
}

function dialogueCard({ entry }, dialogues, catalog) {
    const needs = rulesText(entry.json.when, "when", catalog);
    return { top: whoText(ownersOf(dialogues, entry)), title: titleOf(entry), about: needs ? tr("When: ") + needs : kindOf(entry.json) === "Question" ? linesOf(entry.json)[0] : "", marks: badgesOf(entry.json) };
}

/**
 * graph: from graphOf, keys: what to show. open(kind, id) after a click, chosen: the key of the chosen card.
 * Returns an element, or null when there is nothing to join.
 */
export function flowOf(graph, keys, { dialogues, catalog, open, chosen = "" }) {
    // The order of the file keeps the picture the same after every save.
    const shown = [...graph.nodes.keys()].filter(key => keys.has(key));
    if (shown.length === 0) return null;
    const edges = graph.edges.filter(edge => keys.has(edge.from) && keys.has(edge.to));
    const layout = layoutOf(shown, edges);
    const { at, width, height } = layout;
    const picture = ++pictures;

    const cards = shown.map(key => {
        const node = graph.nodes.get(key);
        const { top, title, about, marks } = isMission(key) ? missionCard(node) : dialogueCard(node, dialogues, catalog);
        const why = edges.filter(edge => edge.to === key).map(edge => `${nameOf(graph.nodes.get(edge.from))}: ${edge.why}`);
        const card = h("button", {
            type: "button", class: "node" + (isMission(key) ? key.startsWith("e:") ? " mission done" : " mission" : ""), "data-key": key, "aria-pressed": String(key === chosen),
            title: [title, about, ...why].filter(Boolean).join("\n"), style: { left: at.get(key).x + "px", top: at.get(key).y + "px", width: NODE.width + "px", height: NODE.height + "px" },
            onclick: () => open(isMission(key) ? "mission" : "dialogue", node.entry.id, key),
            onmouseenter: () => light(key), onfocus: () => light(key), onmouseleave: () => light(chosen), onblur: () => light(chosen),
        }, h("span", { class: "top" }, h("span", { class: "who" }, top), marks), h("span", { class: "title" }, title), h("span", { class: "about" }, about));
        return card;
    });
    const markers = LEGEND.map(([kind]) => svg("marker", { id: `arrow-${picture}-${kind}`, class: "head " + kind, viewBox: "0 0 8 8", refX: 7, refY: 4, markerWidth: 7, markerHeight: 7, orient: "auto" }, svg("path", { d: "M0 0L8 4L0 8z" })));
    const lines = svg("svg", { width, height, "aria-hidden": "true" }, svg("defs", {}, ...markers), ...edges.map(edge => arrow(edge, layout, picture)));

    function light(key) {
        const isLit = edge => edge.dataset.from === key || edge.dataset.to === key;
        lines.classList.toggle("lit", !!key && [...lines.querySelectorAll(".edge")].some(isLit));
        for (const edge of lines.querySelectorAll(".edge")) edge.classList.toggle("on", isLit(edge));
    }

    light(chosen);
    const used = new Set(edges.map(edge => edge.kind));
    const area = h("div", { class: "area", style: { width: width + "px", height: height + "px" } }, lines, cards);
    const canvas = h("div", { class: "canvas" }, area);
    requestAnimationFrame(() => {
        const room = canvas.clientWidth - 2 * PADDING;
        if (room > 0) area.style.zoom = Math.max(SMALLEST, Math.min(1, room / width));
    });
    return h("div", { class: "flow" }, canvas,
        h("div", { class: "legend" }, LEGEND.filter(([kind]) => used.has(kind)).map(([kind, text]) => h("span", { class: kind }, text))));
}

const nameOf = ({ key, entry }) => isMission(key) ? titleOfMission(entry) : titleOf(entry);
