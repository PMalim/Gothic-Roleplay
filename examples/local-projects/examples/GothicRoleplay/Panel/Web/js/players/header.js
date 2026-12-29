// The top of the sheet: who it is and what one can do with somebody who is on the server.
import { confirmed, dialog, field, h } from "../dom.js";
import { live } from "../live.js";
import { pickPlace } from "../map/pick.js";
import { banPlayer, kickPlayer } from "../views/playerActions.js";

export function header(player, change, reload) {
    const place = () => live.state?.players.find(other => other.id === player.id);
    return h("div", { class: "row" },
        h("a", { href: "#/players", class: "back" }, tr("Players")),
        h("h1", {}, player.name),
        h("span", { class: "badge" + (player.isOnline ? " strong" : "") }, player.isOnline ? tr("on the server") : tr("away")),
        h("span", { class: "space" }),
        h("button", { onclick: reload }, tr("Refresh")),
        player.isOnline && h("button", { onclick: () => { location.hash = `#/map/p${player.id}`; } }, tr("On the map")),
        !player.isChoosing && h("button", { onclick: move }, tr("Move there")),
        player.isOnline && h("button", { onclick: write }, tr("Write")),
        player.isOnline && !player.isChoosing && h("button", { onclick: () => change("heal") }, tr("Heal")),
        player.isOnline && !player.isChoosing && h("button", { class: "danger", onclick: kill }, tr("Kill")),
        player.isOnline && h("button", { class: "danger", onclick: () => kickPlayer(player) }, tr("Kick out")),
        h("button", { class: "danger", onclick: () => banPlayer(player.isOnline ? player : { key: player.key, name: player.name }) }, tr("Ban")));

    async function move() {
        const target = await pickPlace(tr`Where to move: ${player.name}?`, place());
        if (target) change("teleport", target);
    }

    async function write() {
        const values = await dialog(tr("Message to the player"), field(tr("Content"), h("input", { name: "text", required: true, maxlength: 200 })), { confirm: tr("Send") });
        if (values) change("message", values);
    }

    async function kill() {
        if (await confirmed(tr("Kill the character?"), tr`${player.name} will die and come back in a moment.`, tr("Kill"))) change("kill");
    }
}
