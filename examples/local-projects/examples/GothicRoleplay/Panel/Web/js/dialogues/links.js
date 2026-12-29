// Cards leading to a dialogue or a mission, and buttons that start a new dialogue with ready content.
import { h } from "../dom.js";
import { icon } from "../ui/icons.js";
import { nameIn } from "../npc/catalog.js";
import { isOnce, kindOf, namedIn, titleOf } from "./book.js";

export const dialogueHref = id => `#/dialogues/list/${encodeURIComponent(id)}`;
export const missionHref = id => `#/missions/missions/${encodeURIComponent(id)}`;
/** The view "Dialogues" then asks only for the words and takes the rest from here. */
export const newDialogueHref = json => dialogueHref("+" + JSON.stringify(json));

const mission = id => nameIn("missions", id) || id;

/** Short badges: once, gives a mission, receives a mission. */
export function badgesOf(json) {
    return [
        kindOf(json) === "Greeting" && h("span", { class: "badge" }, tr("greeting")),
        kindOf(json) === "Farewell" && h("span", { class: "badge" }, tr("farewell")),
        isOnce(json) && h("span", { class: "badge" }, tr("once")),
        namedIn(json, "startMission").map(id => h("span", { class: "badge strong", title: mission(id) }, tr("gives the mission"))),
        namedIn(json, "finishMission").map(id => h("span", { class: "badge strong", title: mission(id) }, tr("ends the mission"))),
    ].flat().filter(Boolean);
}

export const card = (href, title, about, badges = []) => h("a", { class: "goto", href },
    h("span", { class: "what" }, h("span", {}, title), about && h("span", { class: "hint" }, about)), badges, icon("chevron"));

export const dialogueCard = (entry, about) => card(dialogueHref(entry.id), titleOf(entry), about, badgesOf(entry.json));
