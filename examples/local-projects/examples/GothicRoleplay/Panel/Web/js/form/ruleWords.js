// Names of requirements and actions. A new rule of the game shows without an entry here too, under its name from the file.
// [name, what to choose from, a description other than the game's]
const requirements = {
    [tr("Inventory")]: {
        item: [tr("Carries"), "items", tr("At least this many.")],
        noItem: [tr("Does not carry"), "items"],
        gold: [tr("Has gold"), null, tr("In gold pieces.")],
        wears: [tr("Wears"), "items", tr("One of them is enough, equipped or in a scabbard.")],
    },
    [tr("Missions")]: {
        missionAvailable: [tr("Can take the mission"), "missions", tr("For the first time, or again when the mission repeats.")],
        missionNew: [tr("Has not started the mission"), "missions"],
        missionActive: [tr("Has the mission in progress"), "missions", tr("Also when ready to be handed in.")],
        missionReady: [tr("Can hand the mission in"), "missions"],
        missionDone: [tr("Has finished the mission"), "missions"],
    },
    [tr("Dialogues")]: {
        dialogue: [tr("Has held the dialogue"), "dialogues", tr("All of the chosen ones.")],
        noDialogue: [tr("Has not held the dialogue"), "dialogues", tr("None of the chosen ones.")],
        dialogueCount: [tr("How many times the dialogue was held"), "dialogues"],
    },
    [tr("What happened before")]: {
        fact: [tr("It is remembered that"), "facts", tr("All these facts have happened. A fact is written by the action 'Remember'.")],
        noFact: [tr("It has not happened that"), "facts", tr("None of these facts has happened.")],
        counter: [tr("The counter is"), "facts", tr("The counter is changed by the action 'Change a counter'.")],
        cooldown: [tr("Time has passed since"), "facts", tr("So many real minutes since the last change of the fact. A fact that has not happened matches too.")],
    },
    [tr("Relations")]: {
        attitude: [tr("Attitude of the speaker"), "attitudes", tr("One of the chosen is enough.")],
        score: [tr("Score of the relation"), "npcs", tr("Guild, reputation and affinity together, from -100 to 100.")],
        affinity: [tr("Affinity"), "npcs", tr("From -100 to 100.")],
        reputation: [tr("Reputation in the group"), "communities", tr("Reputation of the player in a group, e.g. on a farm or in the city. From -100 to 100.")],
        guild: [tr("Belongs to the guild"), "guilds", tr("One of the chosen is enough.")],
        leader: [tr("Leads the group"), null, tr("The speaker is the leader chosen on the page 'Farms and cities'. When the leader is dead, everybody there counts as one.")],
        talks: [tr("Number of talks"), "npcs", tr("The next talk counts only after 10 minutes.")],
        uses: [tr("The speaker now uses"), "things", tr("An object, an item or a pose from the routine. One of the chosen is enough.")],
    },
    [tr("Player")]: {
        stats: [tr("Attribute"), "stats", tr("Strength, dexterity, skills and others.")],
        health: [tr("Health in percent")],
        armed: [tr("Holds a weapon")],
        recipe: [tr("Knows the recipe"), "recipes", tr("All of the chosen ones.")],
        bonus: [tr("Is under the bonus"), "bonuses", tr("One of the chosen is enough.")],
        level: [tr("Level")],
        points: [tr("Learning points")],
        ill: [tr("Is wounded or has a fever")],
        horse: [tr("Has an own horse")],
        playHours: [tr("Hours on the server")],
    },
    [tr("Work, law and home")]: {
        wage: [tr("Pay waiting"), "communities", tr("Gold for work on the farm of the speaker, or in another group.")],
        bounty: [tr("Killed beasts not paid for"), "visits", tr("Beasts from the page 'Areas'. One of the chosen is enough.")],
        fine: [tr("Has a fine"), "communities", tr("In the group of the speaker, or in another one.")],
        rents: [tr("Rents the room"), "rooms"],
        onPatrol: [tr("Is on a round of the guard")],
        pocket: [tr("Chance to steal from the pocket"), null, tr("In percent. Not met when there is nothing to steal.")],
    },
    [tr("World")]: {
        hours: [tr("Time of day"), null, tr("Hours in the game, they may pass midnight.")],
        dead: [tr("Is dead"), "npcs", tr("All chosen characters.")],
        alive: [tr("Is alive"), "npcs", tr("All chosen characters.")],
        area: [tr("Stands in the area"), "areas", tr("Drawn on the page 'Areas'. One of the chosen is enough.")],
        beasts: [tr("Beasts have come"), "visits", tr("At least one of them is still alive.")],
        chance: [tr("Luck"), null, tr("From 0 to 1, e.g. 0.25 is every fourth time.")],
    },
    [tr("Joining requirements")]: {
        any: [tr("One set is enough"), null, tr("Met when at least one of the variants matches.")],
        not: [tr("It is not so that"), null, tr("Reverses the whole set of requirements.")],
    },
};

const actions = {
    [tr("Items")]: {
        give: [tr("Give an item"), "items"],
        take: [tr("Take an item"), "items", tr("When the player does not have it, the dialogue is greyed out.")],
        gold: [tr("Give or take gold"), null, tr("A negative number takes it.")],
    },
    [tr("Missions")]: {
        startMission: [tr("Give the mission"), "missions"],
        finishMission: [tr("End the mission"), "missions", tr("Takes what is needed and gives the reward.")],
        abandonMission: [tr("Break the mission off"), "missions", tr("Without a penalty.")],
    },
    [tr("Trade")]: {
        market: [tr("Open the market"), "markets", tr("The player sees its goods and prices.")],
    },
    [tr("Work, law and home")]: {
        payWage: [tr("Pay out the wage"), null, tr("Everything that waits in the group of the speaker.")],
        payBounty: [tr("Pay for killed beasts"), "visits", tr("Gold and reputation for each one, as set on the page 'Areas'.")],
        payFine: [tr("Take the fine"), null, tr("When the player does not have enough gold, the dialogue is greyed out.")],
        jail: [tr("Take to the cell"), null, tr("Ends the conversation. Sitting it out settles all fines.")],
        rent: [tr("Rent a room"), "rooms", tr("Take the gold with the action 'Give or take gold'.")],
        patrol: [tr("Start a round of the guard"), "patrols", tr("Not shown to somebody who is already on one.")],
        pickpocket: [tr("Steal from the pocket"), null, tr("A failure ends the conversation with a fine.")],
        horse: [tr("Give a horse"), null, tr("The key of a horse, e.g. npc:horse. It waits in the stable.")],
    },
    [tr("Memory")]: {
        remember: [tr("Remember"), "facts", tr("A fact about the player, for good. The requirement 'It is remembered that' checks it later.")],
        forget: [tr("Forget"), "facts"],
        count: [tr("Change a counter"), "facts"],
        forgetDialogue: [tr("Forget the dialogue"), "dialogues", tr("As if it had never been held: a single one can be held again.")],
    },
    [tr("Relations")]: {
        affinity: [tr("Change the affinity"), "npcs", tr("A negative number takes it.")],
        reputation: [tr("Change the reputation"), "communities", tr("Reputation of the player in a group. A negative number takes it.")],
        guild: [tr("Take into the guild"), "guilds", tr("The player moves to it from the present one.")],
        attack: [tr("Attack the player"), null, tr("The conversation ends, the whole group of the speaker attacks.")],
    },
    [tr("Player")]: {
        experience: [tr("Give experience")],
        points: [tr("Give or take learning points"), null, tr("A negative number takes them, as a teacher does.")],
        cure: [tr("Cure wounds and fever")],
        heal: [tr("Heal (percent of health)")],
        raise: [tr("Raise an attribute for good"), "stats", tr("A negative number lowers it.")],
        learn: [tr("Teach a recipe"), "recipes", tr("The player remembers it for good.")],
        effects: [tr("Effects as after an item"), null, tr("Bonus, mana, sound, visual and others.")],
        teleport: [tr("Move the player"), null, tr("Ends the conversation.")],
    },
    [tr("Scene")]: {
        end: [tr("End the conversation"), null, tr("After the answer the player can only leave.")],
        notice: [tr("Message on the screen")],
        shout: [tr("Shout above the head"), null, tr("Heard by everybody nearby.")],
        npcAnimation: [tr("Animation of the speaker")],
        playerAnimation: [tr("Animation of the player")],
    },
};

function describe(kinds, groups) {
    const known = new Map(Object.entries(groups).flatMap(([group, rules]) => Object.entries(rules).map(([name, [title, source, help]]) => [name, { group, title, source, help }])));
    const order = [...known.keys()];
    return kinds.map(kind => {
        const words = known.get(kind.name) ?? { group: tr("Other"), title: kind.name };
        return { ...kind, ...words, help: words.help ?? kind.help[0].toUpperCase() + kind.help.slice(1) + "." };
    }).sort((a, b) => (order.indexOf(a.name) + 1 || 999) - (order.indexOf(b.name) + 1 || 999));
}

const known = new WeakMap();
/** Rules from the server's dictionary with their names. role: "when" or "do". */
export function kindsOf(catalog, role) {
    if (!known.has(catalog)) known.set(catalog, { when: describe(catalog.requirements, requirements), do: describe(catalog.actions, actions) });
    return known.get(catalog)[role];
}

export const kindNamed = (kinds, name) => kinds.find(kind => kind.name.toLowerCase() === name.toLowerCase());

/** Name of a requirement or action without looking into the catalogue of the game. */
export const ruleTitle = name => [requirements, actions].flatMap(Object.values).find(group => name in group)?.[name][0];
