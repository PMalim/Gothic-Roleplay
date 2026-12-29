// Behaviours in words: kinds of blocks, parameters and one-sentence descriptions.
import { nameIn, thingName } from "../npc/catalog.js";

export const KINDS = [["Fight", tr("Fight and defence")], ["Weapon", tr("Weapon in hand")], ["Talk", tr("Conversation")], ["Greeting", tr("Greeting")], ["Day", tr("Day")], ["Mob", tr("Animals and monsters")], ["Other", tr("Other")]];
export const kindName = kind => KINDS.find(([id]) => id === (kind ?? "Other"))?.[1] ?? kind;

const parameters = {
    talkLines: [tr("Usual answer"), tr("When the player starts to talk.")], friendLines: [tr("Answer to a friend")], coldLines: [tr("Answer to somebody it does not trust")], refuseLines: [tr("Answer to an enemy")],
    shunLines: [tr("Words to send away")], warnLines: [tr("Words about a drawn weapon")], greetGesture: [tr("Gesture of greeting"), tr("An animation, e.g. T_GREETNOV.")], greetLines: [tr("Words of greeting")], alarmLines: [tr("Alarm shout")], fightLines: [tr("Shouts in a fight")], chat: [tr("What it says at work")], lines: [tr("What it says")],
    idle: [tr("Idle animations"), tr("Which ones a body has depends on its MDS.")],
    dodge: [tr("Jumps back after a blow (chance 0-1)")], roam: [tr("Walks around within (cm)")],
    territory: [tr("Defends the place within (cm)")], leash: [tr("Chases no further than (cm)")],
};
export const parameterLabel = name => parameters[name] ?? [name];
export const isLines = (name, value) => Array.isArray(value) || /lines$|^chat$/i.test(name);

const quoted = lines => tr`'${[lines].flat()[0] ?? ""}'`;

const conditions = {
    uses: id => tr`uses: ${thingName(id)}`, hours: ([from, to]) => tr`from ${from} to ${to}`, playerWithin: meters => tr`player closer than ${meters} m`, playerArmed: is => is ? tr("the player holds a weapon") : tr("the player has no weapon"),
    attitude: id => tr`attitude: ${nameIn("attitudes", id.toLowerCase()) || id}`, enemy: is => is ? tr("sees an enemy") : tr("sees no enemy"), attacked: is => is ? tr("somebody hit it") : tr("nobody hits it"),
    healthBelow: percent => tr`health below ${percent}%`, chance: percent => tr`chance ${percent}%`,
};
const steps = {
    say: quoted, animation: id => tr`move ${id}`, wait: seconds => tr`waits ${seconds} s`, lookAtPlayer: () => tr("looks at the player"), goTo: id => tr`goes to ${id}`, wander: () => tr("strolls"),
    useItem: id => tr`uses: ${nameIn("items", id) || id}`, callHelp: () => tr("calls for help"), fight: () => tr("fights"), flee: () => tr("flees"), sheathe: () => tr("sheathes the weapon"), tree: id => tr`tree ${id}`,
};
const told = (words, object) => Object.entries(object ?? {}).map(([key, value]) => words[key]?.(value) ?? key).join(", ");

/** "player closer than 4 m: looks at the player, waits 2 s". */
export function bodyText(body) {
    if (body.tree) return tr`Tree ${body.tree}`;
    const when = told(conditions, body.when);
    const work = (body.do ?? []).map(step => told(steps, step)).join(", ") || tr("does nothing");
    return when ? `${when}: ${work}` : work;
}
