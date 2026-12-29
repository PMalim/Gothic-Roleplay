// The view "Players": who plays, known characters and bans.
import { get, post } from "../api.js";
import { attempt, confirmed, fill, h, tabs } from "../dom.js";
import { onLive } from "../live.js";
import { duration, when } from "../words.js";
import { banPlayer, kickPlayer } from "./playerActions.js";
import { openCard } from "../players/card.js";

function open(host, params) {
    let stop = () => {};
    let tab = "online";
    const page = h("div", { class: "page" });
    fill(host, page);

    // #/players/3: somebody on the server, #/players/key/abc: a known character.
    function show([id, key]) {
        stop();
        stop = () => {};
        if (key) stop = openCard(page, { key });
        else if (id) stop = openCard(page, { id: Number(id) });
        else drawTabs();
    }

    function drawTabs() {
        stop();
        const body = h("div");
        fill(page, h("h1", {}, tr("Players")), tabs([["online", tr("On the server")], ["known", tr("Known characters")], ["bans", tr("Bans")]], tab, next => { tab = next; drawTabs(); }), body);
        stop = { online: online, known: known, bans: banned }[tab](body) ?? (() => {});
    }

    show(params);
    return { close: () => stop(), params: show };
}

const table = (heads, rows, empty) => rows.length === 0
    ? h("p", { class: "muted" }, empty)
    : h("table", {}, h("thead", {}, h("tr", {}, heads.map(head => h("th", {}, head)))), h("tbody", {}, rows));

function online(body) {
    let shown = "";
    return onLive(({ state }) => {
        if (!state) return;
        const text = JSON.stringify(state.players.map(player => [player.id, player.name, player.health, player.ping]));
        if (text === shown) return;
        shown = text;
        fill(body, table(["Nick", tr("Health"), "Ping", ""], state.players.map(player => h("tr", {},
            h("td", {}, h("a", { href: `#/players/${player.id}` , style: { color: "var(--accent-text)" } }, player.name)),
            h("td", {}, `${player.health} / ${player.maxHealth}`),
            h("td", {}, `${player.ping} ms`),
            h("td", {}, h("div", { class: "row" },
                h("button", { onclick: () => { location.hash = `#/map/p${player.id}`; } }, tr("On the map")),
                h("button", { onclick: () => kickPlayer(player) }, tr("Kick out")),
                h("button", { class: "danger", onclick: () => banPlayer(player) }, tr("Ban")))))), tr("There is nobody on the server.")));
    });
}

function known(body) {
    let timer = null;
    const rows = h("div");
    const search = h("input", { type: "search", placeholder: tr("Search a nick"), "aria-label": tr("Search a nick"), oninput: () => { clearTimeout(timer); timer = setTimeout(load, 250); } });
    fill(body, h("div", { style: { margin: "1rem 0", maxWidth: "20rem" } }, search), rows);

    async function load() {
        const query = search.value;
        const result = await attempt(() => get("players", { search: query }));
        if (!result || query !== search.value) return;
        fill(rows, table(["Nick", tr("Last seen"), tr("Game time"), tr("Guild"), ""], result.players.map(player => h("tr", {},
            h("td", {}, h("a", { href: `#/players/key/${encodeURIComponent(player.key)}` }, player.nickname)), h("td", {}, when(player.lastSeenAt)), h("td", {}, duration(player.playSeconds)), h("td", {}, player.guild),
            h("td", {}, h("div", { class: "row" },
                h("button", { onclick: () => renewCode(player) }, tr("Password code")),
                h("button", { class: "danger", onclick: () => banPlayer({ key: player.key, name: player.nickname }) }, tr("Ban")))))),
        tr("There is no such character. Without a database the list is empty.")));
    }

    load();
    return () => clearTimeout(timer);
}

// A player without a password and a code: the administrator gives them a new code and they set the password themselves in
// the game.
async function renewCode(player) {
    if (!await confirmed(tr("Issue a new code?"), tr`The previous recovery code of the account with ${player.nickname} will stop working.`, tr("Issue"))) return;
    const answer = await attempt(() => post("account/code", { key: player.key }));
    if (answer) await confirmed(tr("Pass it to the player"), answer.text + tr(". In the game: 'Forgot password'."), tr("Ready"));
}

function banned(body) {
    async function load() {
        const result = await attempt(() => get("bans"));
        if (!result) return;
        fill(body, table(["Nick", tr("Reason"), tr("Given"), tr("Until when"), ""], result.bans.map(ban => h("tr", {},
            h("td", {}, ban.nickname), h("td", {}, ban.reason || tr("no reason"), ban.hasAddress && h("span", { class: "muted" }, tr(" (with the IP address)"))), h("td", {}, when(ban.createdAt)),
            h("td", { class: ban.isActive ? "" : "muted" }, ban.until ? when(ban.until) + (ban.isActive ? "" : tr(", passed")) : tr("for good")),
            h("td", {}, h("button", { onclick: async () => {
                if (await confirmed(tr("Lift the ban?"), tr`${ban.nickname} will be able to join the server again.`, tr("Lift")) && await attempt(() => post("unban", { id: ban.id }), tr("The ban was lifted."))) load();
            } }, tr("Lift"))))), tr("Nobody is banned.")));
    }
    load();
}

export const players = { title: tr("Players"), open };
