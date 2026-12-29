// "repeat": how many times and how often a player can repeat something. For dialogues and missions.
import { fill, h } from "../dom.js";
import { bind } from "./binding.js";
import { numberInput, segments } from "./controls.js";

const ONCE = "once", ALWAYS = "always", LIMITED = "limited";

function modeOf(rule, isMission) {
    if (!rule) return isMission ? ONCE : ALWAYS;
    if (rule.times === 1) return ONCE;
    return rule.times || rule.minutes ? LIMITED : ALWAYS;
}

/** A mission without "repeat" is done once, everything else can be repeated at will. */
export function repeatInput(value, { isMission = false } = {}) {
    const host = h("div", { class: "rows" });
    let rule = { ...value.get() };
    let mode = modeOf(value.get(), isMission);
    const store = () => value.set({ ...rule });
    const written = { [ONCE]: isMission ? undefined : { times: 1 }, [ALWAYS]: isMission ? {} : undefined, [LIMITED]: { minutes: 60 } };
    const choice = { get: () => mode, set: next => {
        mode = next;
        rule = { ...written[next] };
        value.set(written[next] && { ...rule });
        draw();
    } };

    const draw = () => fill(host,
        h("div", {}, segments(choice, [[ONCE, tr("Once")], [ALWAYS, tr("As often as wanted")], [LIMITED, tr("With a break")]])),
        mode === LIMITED && h("div", { class: "numbers" },
            tr("at most"), numberInput(bind(rule, "times", store), { isWhole: true, label: tr("at most times"), placeholder: tr("no limit") }), tr("times, every"),
            numberInput(bind(rule, "minutes", store), { label: tr("every how many minutes"), placeholder: "0" }), tr("real minutes")));
    draw();
    return host;
}

/** A dialogue writes "once" in short. */
export const repeatOf = (dialogue, changed) => ({
    get: () => dialogue.once ? { times: 1 } : dialogue.repeat,
    set: rule => {
        delete dialogue.once;
        delete dialogue.repeat;
        if (rule?.times === 1) dialogue.once = true;
        else if (rule?.times || rule?.minutes) dialogue.repeat = rule;
        changed();
    },
});
