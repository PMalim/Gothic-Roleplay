// The tab "Relations": communities, characters and the people the player knows by name.
import { confirmed, h } from "../dom.js";
import { bind } from "../form/binding.js";
import { entityInput } from "../form/entity.js";
import { attitudes } from "../words.js";
import { columns, nothing, numberField, section, table } from "./sheet.js";

export function relationsTab(player, change) {
    return columns([communities(player, change), people(player, change)], [characters(player, change)]);
}

function communities(player, change) {
    return section(tr("Communities"),
        nothing(tr("Reputation from -100 to 100.")),
        table([tr("Community"), tr("Attitude"), tr("Reputation"), tr("Revenge")], player.communities.map(place => h("tr", {},
            h("td", {}, place.label),
            h("td", { class: "muted" }, attitudes[place.attitude] ?? "–"),
            h("td", {}, numberField(tr`Reputation: ${place.label}`, place.reputation, value => change("reputation", { community: place.id, value }))),
            h("td", {}, h("input", { type: "checkbox", role: "switch", checked: place.hasVendetta, "aria-label": tr`Revenge: ${place.label}`, onchange: event => change("vendetta", { community: place.id, isOn: event.target.checked }) }))))),
        h("div", {}, h("button", { onclick: async () => {
            if (await confirmed(tr("Forgive everything?"), tr("Grudges, revenge and negative relations of this player will disappear."), tr("Forgive"))) change("forgive");
        } }, tr("Forgive everything"))));
}

function characters(player, change) {
    const added = {};
    const met = player.npcs.map(bond => bond.key);
    const adding = entityInput(bind(added, "npc", () => { if (added.npc) change("affinity", { npc: added.npc, value: 0 }); }), "npcs", { empty: tr("Add a character"), taken: () => met });
    return section(tr("Characters met"), adding,
        player.npcs.length === 0 ? nothing(tr("Nobody yet.")) : table([tr("Character"), tr("Together"), tr("Affinity"), ""], player.npcs.map(bond => h("tr", {},
            h("td", {}, bond.name, h("div", { class: "hint" }, bond.label)),
            h("td", { class: "hint" }, history(bond)),
            h("td", {}, numberField(tr`Affinity: ${bond.name}`, bond.affinity, value => change("affinity", { npc: bond.key, value }))),
            h("td", {}, h("button", { class: "small", title: tr("As if they had never met"), onclick: () => change("forgetNpc", { npc: bond.key }) }, tr("Forget")))))));
}

const history = bond => [
    bond.talks > 0 && tr`talks ${bond.talks}`,
    bond.hits > 0 && tr`blows ${bond.hits}`,
    bond.kills > 0 && tr`kills ${bond.kills}`,
].filter(Boolean).join(", ");

function people(player, change) {
    return section(tr("Players known by name"),
        player.people.length === 0 ? nothing(tr("Nobody yet.")) : table([tr("Name"), tr("Relation"), tr("Note"), ""], player.people.map(person => h("tr", {},
            h("td", {}, person.name), h("td", {}, person.relation), h("td", {}, person.note),
            h("td", {}, h("button", { class: "small", onclick: () => change("forgetPerson", { person: person.key }) }, tr("Forget")))))));
}
