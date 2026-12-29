import { get, post, onSignedOut } from "./api.js";
import { attempt, confirmed, fill, h, toast } from "./dom.js";
import { onLive, startLive, stopLive } from "./live.js";
import { icon } from "./ui/icons.js";
import { areas } from "./views/areas.js";
import { behaviors } from "./views/behaviors.js";
import { crafting } from "./views/crafting.js";
import { dialogues } from "./views/dialogues.js";
import { files } from "./views/files.js";
import { items } from "./views/items.js";
import { journal } from "./views/journal.js";
import { life } from "./views/life.js";
import { markets } from "./views/markets.js";
import { missions } from "./views/missions.js";
import { npcs } from "./views/npcs.js";
import { players } from "./views/players.js";
import { prologue } from "./views/prologue.js";
import { rules } from "./views/rules.js";
import { templates } from "./views/templates.js";
import { trees } from "./views/trees.js";
import { world } from "./views/world.js";

// A view is { title, open(host, params) }; open returns { close, params, isDirty }.
const menu = {
    [tr("Live")]: { map: ["map", world], players: ["people", players], journal: ["history", journal] },
    [tr("Characters")]: { characters: ["person", npcs], behaviors: ["steps", behaviors], places: ["pin", templates], trees: ["tree", trees] },
    [tr("Story")]: { dialogues: ["talk", dialogues], missions: ["flag", missions], prologue: ["people", prologue] },
    [tr("Things and rules")]: { areas: ["area", areas], items: ["bottle", items], crafting: ["hammer", crafting], markets: ["basket", markets], life: ["home", life], rules: ["scales", rules] },
    [tr("For experts")]: { files: ["code", files] },
};
const views = Object.fromEntries(Object.values(menu).flatMap(Object.entries).map(([id, [, view]]) => [id, view]));
const login = document.getElementById("login");
const app = document.getElementById("app");
const host = document.getElementById("view");
let current = null;
let shownHash = "";

function show(id, params) {
    current?.view.close?.();
    fill(host);
    const view = views[id].open(host, params) ?? {};
    current = { id, view };
    const nav = document.getElementById("nav");
    fill(nav, Object.entries(menu).map(([group, entries]) => [h("h2", {}, group), Object.entries(entries).map(([key, [picture, item]]) =>
        h("a", { href: "#/" + key, title: item.title, "aria-current": key === id ? "page" : null }, icon(picture), h("span", {}, item.title)))]));
    nav.querySelector("[aria-current]").scrollIntoView({ block: "nearest", inline: "center" });
}

function route() {
    if (app.hidden) return;
    const [id, ...params] = location.hash.replace(/^#\//, "").split("/").map(decodeURIComponent);
    const wanted = views[id] ? id : "map";
    if (current?.view.isDirty?.() && !confirm(tr("Unsaved changes will be lost. Leave?"))) {
        history.replaceState(null, "", shownHash);
        return;
    }
    shownHash = location.hash;
    if (current?.id === wanted && current.view.params) current.view.params(params);
    else show(wanted, params);
}

function enter() {
    login.hidden = true;
    app.hidden = false;
    startLive();
    route();
}

function leave() {
    stopLive();
    current?.view.close?.();
    current = null;
    fill(host);
    app.hidden = true;
    login.hidden = false;
    document.getElementById("password").focus();
}

login.addEventListener("submit", async event => {
    event.preventDefault();
    const password = document.getElementById("password");
    const error = document.getElementById("login-error");
    error.textContent = "";
    try {
        await post("login", { password: password.value });
        // A restart of the server signs everybody out, so this is when the page may be older than the game.
        location.reload();
    } catch (problem) {
        error.textContent = problem.message;
        password.select();
    }
});

document.getElementById("logout").addEventListener("click", async () => {
    await post("logout").catch(problem => toast(problem.message, "bad"));
    leave();
});

const restart = document.getElementById("restart");
restart.addEventListener("click", async () => {
    const isSure = await confirmed(tr("Restart the server?"), tr("Everybody in the game is disconnected and their characters are saved. The server is back after about 15 seconds; sign in again then."), tr("Restart the server"));
    if (isSure) attempt(() => post("restart"), tr("The server restarts in a few seconds."));
});

const fold = document.getElementById("fold");
fold.append(icon("menu"));
fold.addEventListener("click", () => localStorage.setItem("menu", app.classList.toggle("narrow") ? "narrow" : "wide"));
app.classList.toggle("narrow", localStorage.getItem("menu") === "narrow");

onSignedOut(() => { if (!app.hidden) leave(); });
onLive(({ state, error }) => {
    if (state) restart.hidden = !state.canRestart;
    const status = document.getElementById("status");
    status.classList.toggle("offline", !!error);
    status.textContent = error
        ? error.message
        : tr`${state.time} in the game, players ${state.players.length}, NPCs ${state.npcs.filter(npc => npc.isAlive).length}, memory ${state.memory} MB`;
});

window.addEventListener("hashchange", route);
window.addEventListener("beforeunload", event => { if (current?.view.isDirty?.()) event.preventDefault(); });
get("live").then(enter, leave);
