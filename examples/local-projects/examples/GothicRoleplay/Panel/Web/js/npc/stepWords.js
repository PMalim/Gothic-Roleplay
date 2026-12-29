// Steps of a routine in words, and what is left of them without places.
import { nameIn, thingName } from "./catalog.js";

export const KIND_KEYS = ["mob", "item", "pose", "animation", "wander", "say", "chat", "drawWeapon", "wait"];
/** A step without a chosen thing has its key with an empty value, so it remembers what it is. */
export const kindOf = step => KIND_KEYS.find(key => key in step) ?? "wait";

/**
 * The main thing of an entry, counted the same way as in the game: the object, and without one the item, the pose or the
 * move.
 */
export function mainThing(task) {
    const steps = task.do ?? [];
    return steps.find(step => step.mob)?.mob ?? steps.map(step => step.item ?? step.pose ?? step.animation?.[0]).find(Boolean) ?? "";
}

const words = {
    mob: step => thingName(step.mob) || tr("object?"), item: step => nameIn("items", step.item) || step.item || tr("item?"), pose: step => thingName(step.pose) || tr("pose?"),
    animation: step => step.animation?.map(thingName).join(" / ") || tr("move?"), wander: () => tr("strolls"), say: () => tr("says"), chat: () => tr("says"), drawWeapon: () => tr("draws a weapon"), wait: () => tr("waits"),
};

/** "Rake ×6, says". */
export function stepsText(steps) {
    if (!steps?.length) return tr("stands");
    const counts = new Map();
    for (const step of steps) {
        const text = words[kindOf(step)](step);
        counts.set(text, (counts.get(text) ?? 0) + 1);
    }
    return [...counts].map(([text, count]) => count > 1 ? `${text} ×${count}` : text).join(", ");
}

export const withoutPlaces = steps => (steps ?? []).map(({ at, ...step }) => step);
