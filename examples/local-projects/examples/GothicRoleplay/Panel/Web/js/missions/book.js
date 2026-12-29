// A mission in words: where it is read from, what has to be done and what one gets for it.
import { nameIn } from "../npc/catalog.js";

export const MISSIONS = { path: "missions.json", section: "missions" };
export const titleOfMission = entry => entry.json.title || entry.id;

const items = pairs => Object.entries(pairs ?? {}).map(([id, count]) => `${count} × ${nameIn("items", id) || id}`);

export const goalsText = json => [
    ...items(json.needs),
    ...(json.kills ?? []).map(({ target, name, count = 1 }) => tr`defeat: ${name || nameIn("targets", target) || target}${count > 1 ? " × " + count : ""}`),
    ...(json.crafts ?? []).map(({ recipe, name, count = 1 }) => `${count} × ${name || nameIn("recipes", recipe) || recipe}`),
    ...Object.entries(json.tasks ?? {}).map(([id, text]) => text || id),
].join(", ") || tr("No goal");

export const rewardText = ({ reward = {} }) => [
    reward.gold && tr`${reward.gold} gold`, ...items(reward.items),
    reward.affinity && tr("affinity"), reward.reputation && tr("relation with the group"),
].filter(Boolean).join(", ") || tr("No reward");
