// The state of the world asked for every second, shared by all views.
import { get } from "./api.js";

const PERIOD = 1000;
const listeners = new Set();
let timer = null;
let isRunning = false;

export const live = { state: null, error: null };

export function onLive(listener) {
    listeners.add(listener);
    if (live.state) listener(live);
    return () => listeners.delete(listener);
}

async function refresh() {
    // A hidden tab asks nothing: the server has better things to do.
    if (!document.hidden) {
        try {
            live.state = await get("live");
            live.error = null;
        } catch (error) {
            live.error = error;
        }
        if (isRunning) for (const listener of [...listeners]) listener(live);
    }
    if (isRunning) timer = setTimeout(refresh, PERIOD);
}

export function startLive() {
    if (isRunning) return;
    isRunning = true;
    refresh();
}

export function stopLive() {
    isRunning = false;
    clearTimeout(timer);
}

export const npcByKey = key => live.state?.npcs.find(npc => npc.key === key);
