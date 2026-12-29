// The height at a point of the map. One place often has several levels: a cave, the ground, a storey, a roof, the crown of a
// tree.
import { get } from "../api.js";

export async function levelsAt(x, z) {
    return (await get("heights", { x: Math.round(x), z: Math.round(z) })).levels;
}

/** The surest level: the nearest to the height of a character who stands nearby. */
export function likelyLevel(levels, x, z, people, wanted = null) {
    if (levels.length === 0) return null;
    let height = wanted;
    if (height === null) {
        let nearest = Infinity;
        for (const person of people) {
            const distance = Math.hypot(person.x - x, person.z - z);
            if (distance < nearest) {
                nearest = distance;
                height = person.y;
            }
        }
    }
    return levels.reduce((best, level) => Math.abs(level - height) < Math.abs(best - height) ? level : best);
}
