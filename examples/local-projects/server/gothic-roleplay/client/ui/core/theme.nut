// Colours, fonts, textures and sizes.
UiTheme <- {
    font = "FONT_OLD_10_WHITE_HI.TGA",
    fontBig = "FONT_OLD_20_WHITE_HI.TGA",

    texFill = "WHITE.TGA",
    texUp = "O.TGA",
    texDown = "U.TGA",
    texLeft = "L.TGA",
    texRight = "R.TGA",
    texBarBack = "BAR_BACK.TGA",
    texBar = "BAR_HEALTH.TGA",
    texBarMana = "BAR_MANA.TGA",
    texBarStamina = "BAR_MISC.TGA",

    texAll = "NPCB_ALL.TGA",
    texSword = "NPCB_SWORD.TGA",
    texHelmet = "NPCB_HELMET.TGA",
    texMeteor = "NPCB_METEOR.TGA",
    texApple = "NPCB_APPLE.TGA",
    texFlask = "NPCB_FLASK.TGA",
    texScroll = "NPCB_SCROLL.TGA",
    texBag = "NPCB_BAG.TGA",
    texArm = "NPCB_ARM.TGA",
    texTarget = "NPCB_TARGET.TGA",
    texCoins = "NPCB_COINS.TGA",
    texShield = "NPCB_SHIELD.TGA",
    texDrop = "NPCB_DROP.TGA",
    texDiamond = "NPCB_DIAMOND.TGA",
    texDiamondLine = "NPCB_DIAMOND_LINE.TGA",
    texFlame = "NPCB_FLAME.TGA",
    texEmblem = "NPCB_EMBLEM.TGA",
    texPanel = "WHITE.TGA",
    texPointer = "NPCB_POINTER.TGA",

    texHeart = "NPCB_HEART.TGA",
    texFeather = "NPCB_FEATHER.TGA",
    texBoot = "NPCB_BOOT.TGA",
    texMug = "NPCB_MUG.TGA",
    texLeaf = "NPCB_LEAF.TGA",
    texSkull = "NPCB_SKULL.TGA",
    texNote = "NPCB_NOTE.TGA",
    texBow = "NPCB_BOW.TGA",
    texSpark = "NPCB_SPARK.TGA",
    texGreatsword = "NPCB_GREATSWORD.TGA",
    texCrossbow = "NPCB_CROSSBOW.TGA",

    texHood = "NPCB_HOOD.TGA",
    texHorn = "NPCB_HORN.TGA",
    texMask = "NPCB_MASK.TGA",
    texBadge = "NPCB_BADGE.TGA",
    texBadgeRing = "NPCB_BADGE_RING.TGA",

    texSky = "NPCB_SKY.TGA",
    texSkyGlow = "NPCB_SKY_GLOW.TGA",
    texSkyStars = "NPCB_SKY_STARS.TGA",
    texSun = "NPCB_SUN.TGA",
    texMoon = "NPCB_MOON.TGA",
    texHalo = "NPCB_HALO.TGA",
    texHillsFar = "NPCB_HILLS_FAR.TGA",
    texHillsNear = "NPCB_HILLS_NEAR.TGA",
    texDialRing = "NPCB_DIAL_RING.TGA",


    // One even ground for every window.
    flatPanel = [20, 19, 18, 244],
    flatShade = [14, 14, 15, 242],
    // The only accent: the chosen tab, bars and marks.
    flatFlame = [186, 142, 88, 255],
    flatUnread = [255, 176, 92, 255],
    flatGold = [200, 150, 60, 255],
    giltEdge = [8, 7, 6, 255],
    giltLine = [122, 92, 46, 255],
    flatChat = [20, 19, 18, 130],
    flatChatEdge = [64, 60, 56, 110],
    flatTile = [10, 10, 10, 190],
    flatChosen = [44, 39, 33, 225],
    // An empty place for an item steps back behind the full ones.
    tileEmpty = [10, 10, 10, 90],
    tileEmptyEdge = [64, 60, 56, 110],
    barHealth = [150, 48, 38, 255],
    barMana = [58, 88, 146, 255],
    barStamina = [176, 138, 58, 255],
    flatEdge = [64, 60, 56, 255],
    flatLine = [84, 79, 73, 255],
    // Text has three colours: gold for titles and what is chosen, light for everything to read, grey for hints.
    flatLit = [210, 172, 118, 255],
    flatPaper = [138, 115, 86, 255],
    flatInk = [18, 17, 16, 255],
    flatBadge = [58, 34, 22, 255],
    flatTitle = [210, 172, 118, 255],
    flatValue = [206, 201, 192, 255],
    flatText = [206, 201, 192, 255],
    flatIcon = [146, 141, 133, 255],
    flatDim = [146, 141, 133, 255],
    lobbyDim = [150, 146, 140, 255],
    flatOff = [76, 73, 69, 255],

    plain = [255, 255, 255, 255],
    textShadow = [0, 0, 0, 230],
    select = [150, 84, 46, 110],
    hover = [212, 190, 160, 28],
    dim = [0, 0, 0, 130],

    padding = 14,
    gap = 8,
    rowHeight = 28,
    lineHeight = 20,
    titleHeight = 30,
    scrollbar = 10,
};

UiTheme.window <- UiTheme.flatEdge;
UiTheme.title <- UiTheme.flatTitle;
UiTheme.text <- UiTheme.flatText;
UiTheme.muted <- UiTheme.flatDim;
UiTheme.disabled <- UiTheme.flatOff;
UiTheme.field <- UiTheme.flatEdge;
UiTheme.fieldHover <- UiTheme.flatLit;
UiTheme.fieldPressed <- UiTheme.flatPaper;
UiTheme.fieldFocus <- UiTheme.flatLit;
UiTheme.fieldDisabled <- UiTheme.flatOff;
UiTheme.accent <- UiTheme.flatPaper;
UiTheme.line <- UiTheme.flatLine;
