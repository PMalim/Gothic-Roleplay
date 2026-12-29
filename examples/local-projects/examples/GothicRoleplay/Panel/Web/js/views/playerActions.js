// Kicking out and banning: the same windows on the map and on the list of players.
import { post } from "../api.js";
import { attempt, dialog, field, h, options } from "../dom.js";

const PERIODS = [["1", tr("hour")], ["24", tr("day")], ["168", tr("week")], ["720", tr("30 days")], ["0", tr("for good")]];

export async function kickPlayer(player) {
    const values = await dialog(tr`Kick out: ${player.name}?`, field(tr("Reason (the player will see it)"), h("input", { name: "reason", maxlength: 200 })), { confirm: tr("Kick out"), danger: true });
    return values && attempt(() => post("player/act", { id: player.id, act: "kick", ...values }), tr`${player.name} was kicked out.`);
}

/** player.id: a player on the server; without an id: a character from the database (key). */
export async function banPlayer(player) {
    const isOnline = player.id !== undefined;
    const values = await dialog(tr`Ban: ${player.name}`, [
        field(tr("For how long"), h("select", { name: "hours" }, options(PERIODS, "24"))),
        field(tr("Reason (the player will see it)"), h("input", { name: "reason", maxlength: 200 })),
        isOnline
            ? h("label", { class: "row" }, h("input", { type: "checkbox", name: "withAddress" }), tr("Also the IP address (may cover the household)"))
            : h("p", { class: "muted" }, tr("The player is not on the server, so the ban covers the account with this nick. The computer is added at the next attempt to join.")),
    ], { confirm: tr("Ban them"), danger: true });
    if (!values) return null;
    const who = isOnline ? { id: player.id } : { key: player.key, name: player.name };
    return attempt(() => post("ban", { ...who, ...values, hours: Number(values.hours) }), tr`${player.name} is banned.`);
}
