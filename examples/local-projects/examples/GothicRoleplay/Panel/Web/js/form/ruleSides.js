// Rules that can be about the speaker or about others: two separate types in the list, one name in the file.
// "reputation": 20 is the speaker's group, { "FAC_KHORINIS": 20 } other groups, and { "": 20, "FAC_KHORINIS": 20 } both at once.
const sides = {
    when: {
        affinity: [tr("Affinity of the speaker"), tr("Affinity of another character")],
        reputation: [tr("Relation with the speaker's group"), tr("Relation with another group")],
        score: [tr("Score of the relation with the speaker"), tr("Score of the relation with another character")],
        talks: [tr("Number of talks with the speaker"), tr("Number of talks with another character")],
    },
    do: {
        affinity: [tr("Change the affinity of the speaker"), tr("Change the affinity of another character")],
        reputation: [tr("Change the relation with the speaker's group"), tr("Change the relation with another group")],
    },
};

const isMap = content => typeof content === "object" && content !== null && !Array.isArray(content) && !("min" in content || "max" in content);

/** Types to choose from: [{ key, side, title, … }]. side: "own" is the speaker, "other" the others, empty: no division. */
export const typesOf = (kinds, role) => kinds.flatMap(kind => {
    const titles = sides[role][kind.name];
    return titles ? ["own", "other"].map((side, index) => ({ ...kind, side, key: `${kind.name}:${side}`, title: titles[index] })) : [{ ...kind, side: "", key: kind.name }];
});

/** Whether every thing of this type gets its own row, e.g. two items are two rows "Give an item". */
export const splits = type => type.shape === "Items" || (["Ranges", "Amounts"].includes(type.shape) && type.side !== "own");

function pairsOf(content) {
    const pairs = isMap(content) ? Object.entries(content) : [content].flat().map(id => [id, 1]);
    return pairs.length === 0 ? [{}] : pairs.map(([id, value]) => ({ [id]: value }));
}

/** One entry of the file as rows of the form: [{ key, content }]. */
export function rowsOf(name, content, role, types) {
    const type = types.find(item => item.name.toLowerCase() === name.toLowerCase());
    if (!type) return [{ key: name, content }];
    if (!sides[role][type.name]) return splits(type) ? pairsOf(content).map(pair => ({ key: type.key, content: pair })) : [{ key: type.key, content }];
    const isOwn = typeof content !== "string" && !isMap(content);
    const { "": own, ...others } = isOwn ? { "": content } : typeof content === "string" ? { [content]: 1 } : content;
    return [
        ...(own === undefined ? [] : [{ key: type.name + ":own", content: own }]),
        ...(own === undefined || Object.keys(others).length > 0 ? pairsOf(others).map(pair => ({ key: type.name + ":other", content: pair })) : []),
    ];
}

const nameOf = row => row.key.split(":")[0];
const asMap = row => row.key.endsWith(":own") ? { "": row.content } : row.content;

/** Two rows of the same type as one entry, or null when impossible: two identical things, two texts. */
function merge(first, second) {
    const maps = [asMap(first), asMap(second)];
    if (!maps.every(isMap)) return null;
    const [ids, others] = maps.map(Object.keys);
    return ids.some(id => others.includes(id)) ? null : { ...maps[0], ...maps[1] };
}

/** Rows back into { name: value }. null: impossible this way, a list is needed. */
export function join(rows) {
    const rules = {};
    const merged = {};
    for (const row of rows) {
        const name = nameOf(row);
        const content = name in merged ? merge(merged[name], row) : row.content;
        if (content === null) return null;
        merged[name] = name in rules ? { key: name, content } : row;
        rules[name] = content;
    }
    return rules;
}

/** Rows as a list in order. Neighbouring things of the same type stay together. */
export function toList(rows) {
    const groups = [];
    for (const row of rows) {
        const joined = groups.length > 0 && nameOf(groups.at(-1)[0]) === nameOf(row) && join([...groups.at(-1), row]);
        if (joined) groups.at(-1).push(row);
        else groups.push([row]);
    }
    return groups.map(join);
}
