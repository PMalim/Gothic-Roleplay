// The tab "Character": the state, attributes, level and everyday life.
import { facts, field, h, options } from "../dom.js";
import { bind } from "../form/binding.js";
import { entityInput } from "../form/entity.js";
import { duration, when } from "../words.js";
import { columns, nothing, numberField, section, table } from "./sheet.js";

const MOST = 1000000;

export function characterTab(player, catalog, change) {
    return columns(
        [who(player, catalog, change), growth(player, change), property(player, change), look(player, change)],
        [attributes(player, change), money(player, catalog, change)]);
}

function who(player, catalog, change) {
    const body = player.body;
    return section(tr("Character"),
        facts([
            [tr("Health"), body && `${body.health} / ${body.maxHealth}`],
            [tr("Mana"), body && `${body.mana} / ${body.maxMana}`],
            [tr("Stamina"), body && `${body.stamina} / ${body.maxStamina}`],
            [tr("Position"), body && `${Math.round(body.x)}, ${Math.round(body.y)}, ${Math.round(body.z)}`],
            [tr("Instance"), body?.instance],
            [tr("IP address"), body?.address],
            [tr("Game time"), duration(player.playSeconds)],
            [tr("Where from"), player.home],
            [tr("Occupation"), player.calling],
            [tr("Brotherhood"), player.company],
        ]),
        field(tr("Guild"), h("select", { onchange: event => change("guild", { guild: event.target.value }) }, options(Object.entries(catalog.guilds), player.guild))));
}

function attributes(player, change) {
    return section(tr("Attributes"),
        nothing(tr("The change is what the character has gained for good, on top of the usual value.")),
        table([tr("Attribute"), tr("Now"), tr("Difference")], player.attributes.map(item => h("tr", {},
            h("td", {}, item.name),
            h("td", { class: "number" }, item.value ?? "–"),
            h("td", {}, numberField(item.name, item.raised, value => change("attribute", { attribute: item.id, value }), { min: -1000, max: 1000 }))))));
}

function growth(player, change) {
    const life = player.life;
    return section(tr`Level ${life.level}`,
        h("div", { class: "fields" },
            field(tr("Experience"), numberField(tr("Experience"), life.experience, value => change("experience", { value }), { min: 0, max: MOST }), tr`Next level at ${life.nextLevel}.`),
            field(tr("Learning points"), numberField(tr("Learning points"), life.points, value => change("points", { value }), { min: 0, max: 1000 })),
            field(tr("Satiety"), numberField(tr("Satiety"), life.food, value => change("food", { value }), { min: 0, max: 100 }), tr("From 0 to 100."))),
        facts([
            [tr("Wound"), life.wound > 0 && tr`${life.wound} min left`],
            [tr("Fever"), life.fever > 0 && tr`${life.fever} min left`],
            [tr("In the cell"), life.sentence > 0 && tr`${Math.ceil(life.sentence / 60)} min left`],
        ].filter(([, value]) => value)),
        h("div", { class: "row" },
            (life.wound > 0 || life.fever > 0) && h("button", { onclick: () => change("cure") }, tr("Cure")),
            life.sentence > 0 && h("button", { onclick: () => change("release") }, tr("Let out of the cell"))));
}

function money(player, catalog, change) {
    const most = { min: 0, max: MOST };
    return section(tr("Pay and fines"),
        table([tr("Community"), tr("Pay waiting"), tr("Fine")], Object.entries(catalog.communities).map(([community, label]) => h("tr", {},
            h("td", {}, label),
            h("td", {}, numberField(tr`Pay waiting: ${label}`, player.life.wages[community] ?? 0, value => change("wage", { community, value }), most)),
            h("td", {}, numberField(tr`Fine: ${label}`, player.life.fines[community] ?? 0, value => change("fine", { community, value }), most))))));
}

function property(player, change) {
    const owned = { horse: player.life.horse || undefined };
    return section(tr("Property"),
        field(tr("Own horse"), entityInput(bind(owned, "horse", () => change("horse", { npc: owned.horse ?? "" })), "horses", { empty: tr("None") })),
        facts(player.life.rooms.map(room => [room.name, tr`until ${when(room.until)}`])));
}

function look(player, change) {
    const text = h("textarea", { rows: 6, maxlength: 600 }, player.description);
    return section(tr("Description seen by others"), text,
        h("div", {}, h("button", { onclick: () => change("description", { text: text.value }) }, tr("Save the description"))));
}
