// Requirements and actions in one sentence, e.g. "Carries: 5 × Turnip · Guild: farmers".
import { nameIn } from "../npc/catalog.js";
import { kindNamed, kindsOf } from "./ruleWords.js";

const isRange = value => typeof value === "object" && value !== null && Object.keys(value).every(key => key === "min" || key === "max");
const rangeText = value => typeof value === "number" ? tr`from ${value}`
    : value.min === undefined ? tr`to ${value.max}` : value.max === undefined ? tr`from ${value.min}` : tr`from ${value.min} to ${value.max}`;
const signed = value => typeof value === "number" && value > 0 ? `+${value}` : String(value);

function valueText(kind, value, role, catalog) {
    const name = id => id === "" ? tr("with the speaker") : nameIn(kind.source, id) || id;
    const names = () => [value].flat().map(name).join(", ");
    const pairs = write => typeof value === "object" && !Array.isArray(value) ? Object.entries(value).map(([id, item]) => write(name(id), item)).join(", ") : names();
    switch (kind.shape) {
        case "Flag": return value ? "" : tr("no");
        case "Items": return pairs((title, count) => count === 1 ? title : `${count} × ${title}`);
        case "Names": case "Text": return names();
        case "Range": return rangeText(value);
        case "Ranges": return typeof value === "number" || isRange(value) ? rangeText(value) : pairs((title, range) => `${title} ${rangeText(range)}`);
        case "Amounts": return typeof value === "number" ? signed(value) : pairs((title, amount) => `${title} ${signed(amount)}`);
        case "Hours": return value.join("–");
        case "Cooldown": return tr`'${value.fact}' ${value.minutes} min`;
        case "Point": return `${value.x}, ${value.z}`;
        case "Effects": return `${value.length}`;
        case "Requirement": return rulesText(value, role, catalog);
        case "Requirements": return value.map(set => rulesText(set, role, catalog)).join(tr(" or "));
        default: return String(value);
    }
}

export function rulesText(value, role, catalog) {
    const kinds = kindsOf(catalog, role);
    return [value ?? {}].flat().flatMap(Object.entries).map(([name, content]) => {
        const kind = kindNamed(kinds, name);
        if (!kind) return name;
        try {
            const text = valueText(kind, content, role, catalog);
            return text ? `${kind.title}: ${text}` : kind.title;
        } catch {
            // Half-written values are normal while somebody is typing.
            return kind.title;
        }
    }).join(" · ");
}
