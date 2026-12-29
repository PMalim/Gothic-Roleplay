// Where it happens: the road below the farm of Bengar. Heights are of the ground, measured in the world of the game.
PrologueWreckAt <- { x = 45075.0, y = 2783.0, z = -20568.0 };
PrologueHeroAt <- { x = 48261.0, y = 2937.0, z = -18482.0 };

// The road the paladins come by: x, height, z. It leads over a bridge.
PrologueRoad <- [
    [42147.0, 2691.0, -15311.0],
    [41498.0, 2682.0, -16379.0],
    [40932.0, 2731.0, -17311.0],
    [40932.0, 2833.0, -17800.0],
    [40932.0, 2874.0, -18239.0],
    [41266.0, 2735.0, -18611.0],
    [41575.0, 2731.0, -18954.0],
    [43147.0, 2731.0, -19454.0],
    [44147.0, 2731.0, -20197.0],
];

// Behind the road everybody goes their own way around the wreck.
PrologueWays <- [
    [[44650.0, 2741.0, -20190.0], [45250.0, 2806.0, -20060.0], [45750.0, 2853.0, -20120.0]],
    [[44500.0, 2736.0, -20800.0], [44950.0, 2765.0, -21060.0], [45450.0, 2816.0, -21000.0]],
    [[44400.0, 2733.0, -19960.0], [44950.0, 2790.0, -19780.0], [45350.0, 2830.0, -19720.0]],
];

// From the wreck to the hero.
PrologueLastWay <- [
    [45750.0, 2853.0, -20120.0],
    [46379.0, 2908.0, -19826.0],
    [46802.0, 2920.0, -19552.0],
    [47406.0, 2972.0, -19109.0],
    [47810.0, 2940.0, -18813.0],
    [47985.0, 2934.0, -18684.0],
];

PrologueWolves <- [
    { x = 44790.0, z = -20340.0, angle = 200.0, name = "LAB_WEREWOLF" },
    { x = 44560.0, z = -20640.0, angle = 60.0, name = "LAB_WEREWOLF" },
    { x = 44980.0, z = -19930.0, angle = 200.0, name = "LAB_WEREWOLF" },
];

PrologueDeadHorses <- [
    { x = 44770.0, z = -20470.0, angle = 285.0, name = "LAB_HORSE_CHESTNUT" },
    { x = 44690.0, z = -20720.0, angle = 255.0, name = "LAB_HORSE" },
];

PrologueCoachman <- { x = 45230.0, z = -20350.0, angle = 120.0 };

// The real ground wins over the measured one, unless the ray met something else, e.g. a roof or a hole.
function prologueGround(x, z, measured) {
    local found = npcbGroundY(x, measured + 150.0, z, 400.0);
    return found != null && fabs(found - measured) < 120.0 ? found : measured;
}
