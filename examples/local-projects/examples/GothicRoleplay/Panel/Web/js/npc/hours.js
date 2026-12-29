// Hours of the day, shared by the sheet of a character and ready routines.
import { h } from "../dom.js";

const minutes = text => Number(text.slice(0, 2)) * 60 + Number(text.slice(3, 5));

/** When the day has a gap or two entries at once. */
export function gapsIn(day) {
    const covered = new Uint8Array(1440);
    for (const task of day) {
        const from = minutes(task.from ?? "00:00") % 1440;
        const length = ((minutes(task.to ?? "24:00") - from) % 1440 + 1440) % 1440 || 1440;
        for (let i = 0; i < length; i++) covered[(from + i) % 1440]++;
    }
    const problems = [];
    if (covered.includes(0)) problems.push(tr("The day has a gap: the character then goes on with what was before it."));
    if (covered.some(count => count > 1)) problems.push(tr("The entries overlap: the first from the top counts."));
    return problems;
}

/** <input type=time> does not know 24:00, so the end of the day is written in it as midnight. */
export function hourInput(task, key, store) {
    const input = h("input", { type: "time", required: true, "aria-label": key === "from" ? tr("from") : tr("to"), value: task[key] === "24:00" ? "00:00" : task[key], onchange: () => {
        if (input.value === "") return;
        task[key] = key === "to" && input.value === "00:00" ? "24:00" : input.value;
        store();
    } });
    return input;
}
