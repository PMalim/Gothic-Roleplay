// Areas with what belongs to them in other files: crops (missions.json), work places (life.json), dialogues.
import { get, post } from "../api.js";
import { loadEntries, saveEntry } from "../content/api.js";
import { codeFrom, freeCode, withoutPrefix } from "../content/ids.js";
import { DIALOGUES } from "../dialogues/book.js";
import { likelyLevel, levelsAt } from "../map/heights.js";
import { live } from "../live.js";
import { contains, sizeOf } from "./shape.js";

const AREAS = { path: "areas.json", section: "areas" };
const CROPS = { path: "missions.json", section: "fields" };
const JOBS = { path: "life.json", section: "jobs" };
/** Ground further from the usual height of the area is a roof, a tree or a cave (cm). */
const SLOPE = 600;

const copyOf = entry => ({ entry, json: structuredClone(entry.json) });
const isChanged = part => part.entry.version === "" || JSON.stringify(part.json) !== JSON.stringify(part.entry.json);
const same = (one, other) => String(one).toLowerCase() === String(other).toLowerCase();

export class AreaBook {
    areas = [];
    crops = [];
    jobs = [];
    dialogues = [];

    async load() {
        [this.areas, this.crops, this.jobs, this.dialogues] = await Promise.all([loadEntries(AREAS), loadEntries(CROPS), loadEntries(JOBS), loadEntries(DIALOGUES)]);
    }

    find = id => this.areas.find(area => same(area.id, id));
    childrenOf = id => this.areas.filter(area => same(area.json.inside ?? "", id));

    /** Whose land it is: own community or of the nearest area around. */
    communityOf(json) {
        for (let current = json, i = 0; current && i < 20; i++) {
            if (current.community) return current.community;
            current = this.find(current.inside ?? "")?.json;
        }
        return "";
    }

    /** The smallest area at this point. */
    at(x, z, except = "") {
        return this.areas.filter(area => area.id !== except && contains(area.json.shape, x, z)).sort((a, b) => sizeOf(a.json.shape) - sizeOf(b.json.shape))[0];
    }

    /** Everything one form edits, saved together. */
    draftOf(entry) {
        return {
            area: copyOf(entry),
            crops: this.crops.filter(crop => same(crop.json.area ?? "", entry.id)).map(copyOf),
            jobs: this.jobs.map(copyOf),
            removed: [],
        };
    }

    isDirty = draft => isChanged(draft.area) || draft.removed.length > 0 || draft.crops.some(isChanged) || draft.jobs.some(isChanged);

    cropIds = draft => [...this.crops, ...draft.crops.map(crop => crop.entry)].map(entry => entry.id);
    visitIds = draft => [...this.areas.filter(area => area.id !== draft.area.entry.id).map(area => area.json), draft.area.json].flatMap(json => Object.keys(json.beasts ?? {}));

    newCrop(draft, json) {
        const id = freeCode(this.cropIds(draft), codeFrom(`${withoutPrefix(draft.area.entry.id, "areas")}_${tr("crop")}`, "fields"));
        draft.crops.push({ entry: { path: CROPS.path, id, json: {}, version: "" }, json });
    }

    /** The area first, because the rest points at it. */
    async save(draft) {
        const notes = [];
        const store = async (part, section, list) => {
            if (!isChanged(part)) return;
            const json = structuredClone(part.json);
            const saved = await saveEntry(part.entry, section, part.entry.id, json);
            list.splice(0, list.length, ...list.filter(entry => entry.id !== part.entry.id), saved.entry);
            part.entry = saved.entry;
            notes.push(...saved.notes ?? []);
        };
        await store(draft.area, AREAS.section, this.areas);
        for (const crop of draft.crops) await store(crop, CROPS.section, this.crops);
        for (const job of draft.jobs) await store(job, JOBS.section, this.jobs);
        while (draft.removed.length > 0) {
            const { entry } = draft.removed[0];
            await saveEntry(entry, CROPS.section, entry.id, null);
            this.crops = this.crops.filter(crop => crop.id !== entry.id);
            draft.removed.shift();
        }
        return { notes: [...new Set(notes)] };
    }

    /** Crops stay in the world at their points, only without the area. */
    async remove(entry) {
        for (const crop of this.crops.filter(crop => same(crop.json.area ?? "", entry.id))) {
            const { area, ...json } = crop.json;
            const saved = await saveEntry(crop, CROPS.section, crop.id, json);
            this.crops = [...this.crops.filter(other => other.id !== crop.id), saved.entry];
        }
        await saveEntry(entry, AREAS.section, entry.id, null);
        this.areas = this.areas.filter(area => area.id !== entry.id);
    }

    async addDialogue(id, json) {
        const wanted = freeCode(this.dialogues.map(dialogue => dialogue.id), id);
        const saved = await saveEntry({ path: DIALOGUES.path, id: wanted, json, version: "" }, DIALOGUES.section, wanted, json);
        this.dialogues.push(saved.entry);
    }
}

/** Points [x, z] → [x, y, z] on the ground of the area; those without ground are left out. */
export async function onGround(points, near) {
    const { heights } = await post("areas/ground", { points: points.map(([x, z]) => [Math.round(x), Math.round(z)]), near });
    return points.map(([x, z], index) => [Math.round(x), heights[index], Math.round(z)]).filter(([, y]) => y !== null && Math.abs(y - near) <= SLOPE);
}

/** The usual height at a point: as the characters nearby stand. */
export async function groundAt(x, z) {
    return likelyLevel(await levelsAt(x, z).catch(() => []), x, z, live.state?.npcs ?? []) ?? 0;
}

export const loadState = () => get("areas");
