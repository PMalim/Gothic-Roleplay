// Requirements ("when") and actions ("do"): in every row a list with the type, and next to it a field chosen for its value.
import { bind } from "./binding.js";
import { join, rowsOf, splits, toList, typesOf } from "./ruleSides.js";
import { ruleValue, startOf } from "./ruleValues.js";
import { kindsOf } from "./ruleWords.js";
import { typedRows } from "./typedRows.js";

/**
 * role: "when" are requirements, "do" are actions, which can stand in order and repeat. empty: the sentence when there is
 * nothing. quick: the most frequent actions at hand.
 */
export function rulesEditor(value, role, context, { empty = "", quick = [] } = {}) {
    const isAction = role === "do";
    const types = typesOf(kindsOf(context.catalog, role), role).map(type => ({ ...type, words: type.name, isMany: isAction || splits(type) }));
    // A list keeps the order and may repeat a rule; an object is the same rules at once.
    const wasList = Array.isArray(value.get());
    const rows = [value.get() ?? {}].flat().flatMap(Object.entries).flatMap(([name, content]) => rowsOf(name, content, role, types));

    function store() {
        const joined = join(rows);
        if (rows.length === 0) value.set(undefined);
        else value.set(isAction && (wasList || !joined) ? toList(rows) : joined);
    }

    const takenBy = (key, row) => rows.filter(other => other !== row && other.key === key).flatMap(other => Object.keys(other.content));

    return typedRows({
        rows, types, store, startOf, empty, quick,
        add: isAction ? tr("Add an action") : tr("Add a requirement"),
        placeholder: isAction ? tr("What should happen?") : tr("What has to be met?"),
        valueOf: (type, row) => ruleValue(type, bind(row, "content", store), role, context, () => takenBy(row.key, row)),
        // A close type, e.g. "has the mission" instead of "finished the mission", keeps what was typed.
        isAlike: (old, next, row) => old.shape === next.shape && old.source === next.source && old.side === next.side
            && !(splits(next) && takenBy(next.key, row).includes(Object.keys(row.content)[0])),
    });
}
