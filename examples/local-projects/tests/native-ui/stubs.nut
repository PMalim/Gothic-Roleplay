KEY_F5 <- 63;
Fake <- {
    now = 1000,
    cursor = { x = 0, y = 0 },
    cursorOn = false,
    controlsOff = false,
    down = {},
    button = false,
    handlers = {},
    cancelled = false,
    views = [],
    z = 0,
    font = "FONT_DEFAULT.TGA",
    fontScale = 1.0,
    clipboard = "",
    joinMessages = 3,
    chatOpen = false,
    console = false,
    screen = { x = 1920, y = 1080, bpp = 32 },
};

local names = split(
    "ESCAPE 1 2 3 4 5 6 7 8 9 0 BACK TAB RETURN LCONTROL RCONTROL LSHIFT RSHIFT LMENU RMENU SPACE HOME END UP DOWN LEFT RIGHT PRIOR NEXT DELETE NUMPADENTER A C X V G T F4 F7 F8 H J L B",
    " "
);

foreach (i, name in names) {
    getroottable()["KEY_" + name] <- i + 1;
}

MOUSE_BUTTONLEFT <- 500;
MOUSE_BUTTONRIGHT <- 501;
ALPHA_FUNC_BLEND <- 2;

addEventHandler <- function(event, callback, priority = 9999) {
    if (!(event in Fake.handlers)) {
        Fake.handlers[event] <- [];
    }

    Fake.handlers[event].append({ callback = callback, priority = priority });
    Fake.handlers[event].sort(@(x, y) x.priority <=> y.priority);
};

removeEventHandler <- function(event, callback) {
    Fake.handlers[event] = Fake.handlers[event].filter(@(i, handler) handler.callback != callback);
};

function fire(event, ...) {
    Fake.cancelled = false;
    if (event in Fake.handlers) {
        foreach (handler in Fake.handlers[event]) {
            handler.callback.acall([getroottable()].extend(vargv) || [getroottable()]);
        }
    }

    return Fake.cancelled;
}

cancelEvent <- function() {
    Fake.cancelled = true;
};

getTickCount <- @() Fake.now;
FakeClock <- { day = 1, hour = 12, min = 0 };
getTime <- @() clone FakeClock;
getResolution <- @() Fake.screen;
getCursorPositionPx <- @() Fake.cursor;
isCursorVisible <- @() Fake.cursorOn;

setCursorVisible <- function(on) {
    Fake.cursorOn = on;
};

isControlsDisabled <- @() Fake.controlsOff;

disableControls <- function(on) {
    Fake.controlsOff = on;
};

isKeyPressed <- @(key) key in Fake.down;
isMouseBtnPressed <- @(button) Fake.button;
chatInputIsOpen <- @() Fake.chatOpen;
isConsoleOpen <- @() Fake.console;

clearMultiplayerMessages <- function() {
    Fake.joinMessages = 0;
}

setClipboardText <- function(text) {
    Fake.clipboard = text;
};

textGetFont <- @() Fake.font;

textSetFont <- function(font) {
    Fake.font = font;
};

function fakeWidth(text, font) {
    local total = 0;
    local widths = FakeFonts[font];

    foreach (char in text) {
        total += widths[char & 0xFF] + 1;
    }

    return total > 0 ? total - 1 : 0;
}

textWidthPx <- @(text) (fakeWidth(text, Fake.font) * Fake.fontScale).tointeger();

function needInt(...) {
    foreach (value in vargv) {
        if (typeof value != "integer") {
            throw "oczekiwano int, jest " + typeof value + " " + value;
        }
    }
}

class FakeColor {
    r = 255;
    g = 255;
    b = 255;
    a = 255;

    function set(nr, ng, nb) {
        needInt(nr, ng, nb);
        r = nr;
        g = ng;
        b = nb;
    }
}

class FakeView {
    visible = false;
    zIndex = 0;
    x = 0;
    y = 0;
    w = 0;
    h = 0;
    color = null;
    alphaFunc = 0;
    autoUpdateViewport = false;

    constructor() {
        color = FakeColor();
        Fake.views.append(this.weakref());
        top();
    }

    function top() {
        zIndex = ++Fake.z;
    }

    function setPositionPx(nx, ny) {
        needInt(nx, ny);
        x = nx;
        y = ny;
    }

    function setSizePx(nw, nh) {
        needInt(nw, nh);
        w = nw;
        h = nh;
    }
}

class Sprite extends FakeView {
    file = "";
    uv = "0,0,1,1";

    constructor(x, y, w, height, txt) {
        base.constructor();
        file = txt;
    }

    function setUV(x, y, char, d) {
        uv = x + "," + y + "," + char + "," + d;
    }
}

class ItemRender extends FakeView {
    instance = "";
    lightingswell = false;

    constructor(x, y, w, height, name) {
        base.constructor();
        instance = name;
    }
}

class Label extends FakeView {
    text = "";
    font = "FONT_DEFAULT.TGA";
    sx = 1.0;
    width = 400;
    height = 150;

    constructor(x, y, value) {
        base.constructor();
        text = value;
    }

    function setScale(x, y) {
        sx = x;
    }

    function setPosition(x, y) {
        needInt(x, y);
    }
}

LocalStorage <- {
    data = {},

    function getItem(key) {
        return key in data ? data[key] : null;
    },

    function setItem(key, value) {
        data[key] <- value;
    },

    function removeItem(key) {
        if (key in data) {
            delete data[key];
        }
    },
};

Chat <- {
    visible = true,
    calls = 0,

    function _calcPosition() {
        calls++;
    },
};

heroId <- 0;

foreach (i, name in split(
    "LEFT RIGHT UP DOWN ACTION WEAPON INVENTORY END LAME_HEAL LAME_POTION SCREEN_LOG SCREEN_STATUS",
    " "
)) {
    getroottable()["GAME_" + name] <- i;
}
foreach (i, name in ["SMOVE", "STRAFELEFT", "STRAFERIGHT", "SNEAK"]) {
    getroottable()["GAME_" + name] <- 60 + i;
}

FakeGame <- {
    items = [],
    disabledKeys = {},
    endKeys = [KEY_ESCAPE],
    inventoryKeys = [KEY_TAB],
    used = [],
    sent = [],
    dead = false,
    water = 0,
    weapon = 0,
    mob = null,
    equipWorks = true,
    focus = null,
    people = {},
};

NpcbEditor <- { visible = false };
NpcbCam <- { on = false };

class FakeItem {
    instance = "";
    name = "";
    description = "";
    mainflag = 0;
    flags = 0;
    scemeName = "";
    amount = 1;
    texts = null;
    damage = 0;
    protection = 0;
    condition = null;
    value = 0;
    mag_circle = 0;
    conditions = null;

    constructor(instance, title, mainflag, flags = 0, amount = 1, texts = null, scemeName = "") {
        this.instance = instance;
        this.description = title;
        this.mainflag = mainflag;
        this.flags = flags;
        this.amount = amount;
        this.texts = texts != null ? texts : [];
        this.scemeName = scemeName;
        this.conditions = [[0, 0], [0, 0], [0, 0]];
    }

    function setCondAtr(i, attribute) {
        conditions[i][0] = attribute;
    }

    function setCondValue(i, value) {
        conditions[i][1] = value;
    }

    function getDamage(type) {
        return type == 2 ? damage : 0;
    }

    function getProtection(type) {
        return type == 2 ? protection : 0;
    }

    function getCondAtr(i) {
        return i == 0 && condition != null ? condition[0] : 0;
    }

    function getCondValue(i) {
        return i == 0 && condition != null ? condition[1] : 0;
    }

    function getText(i) {
        return i < texts.len() ? texts[i][0] : "";
    }

    function getCount(i) {
        return i < texts.len() ? texts[i][1] : 0;
    }
}

NpcTalkMessage <- @(hello) ({ hello = hello });
RideStateMessage <- "ride.state";
RideInputMessage <- @(motion) ({ motion = motion });
PlayerIdentityMessage <- "identity";
SpeechHeardMessage <- "heard";
RelationsMessage <- "relations";
TerritoryMessage <- "territory";
SpeechMessage <- @(mode, text) ({ mode = mode, text = text });
RelationsRequestMessage <- @(open) ({ open = open });
DialogueMessage <- "dialogue";
DialogueEndMessage <- "dialogue.end";
TradeMessage <- "trade";
DialogueChoiceMessage <- @(option) ({ option = option });
TradeRequestMessage <- @(buys, item, amount) ({ buys = buys, item = item, amount = amount });
getVectorAngle <- @(x1, z1, x2, z2) 90.0;

setPlayerAngle <- function(id, angle) {
    FakeGame.angle <- angle;
};

function fakeDialogue(question = "") {
    CSharpProtocol.handlers[DialogueMessage]({
        npc = 40,
        name = "Bosper",
        question = question,
        answer = uiPl("Jestem Bosper. Robię łuki dla całego miasta, a skóry skupuję od myśliwych z okolicznych lasów."),
        options = [
            uiPl("Kim jesteś?"),
            "Opowiedz mi o tym miejscu.",
            uiPl("Co o mnie myślicie?"),
            uiPl("Co słychać?"),
            uiPl("Pokaż mi swoje towary."),
            "KONIEC",
        ],
        locked = [false, false, false, false, false, false],
    });
}

function fakeTrade(gold = 140, wanted = 3) {
    CSharpProtocol.handlers[TradeMessage]({
        npc = 40,
        name = "Targowisko Bospera",
        gold = gold,
        goods = ["ITRW_BOW_L_01", "ITRW_ARROW", "ITBE_ADDON_LEATHER_01"],
        goodsTitles = [uiPl("Krótki łuk"), uiPl("Strzała"), uiPl("Skórzany pas")],
        goodsAmounts = [1, 30, 1],
        goodsPrices = [120, 1, 250],
        wanted = FakeGame.items.map(@(item) item.instance),
        wantedAmounts = FakeGame.items.map(@(item) wanted),
        wantedPrices = FakeGame.items.map(@(item) 7),
    });
}

class PersonMemoryMessage {
    key = "";
    name = "";
    relation = "";
    note = "";

    constructor(key, name, relation, note) {
        this.key = key;
        this.name = name;
        this.relation = relation;
        this.note = note;
    }
}
BedMessage <- @(lying) ({ bed = lying });
ItemStopMessage <- @() ({ stop = true });
ItemUseMessage <- @(item) ({ use = item });
ItemCatalogMessage <- "items.catalog";
GearMessage <- "items.gear";
ItemUseStateMessage <- "items.use";
BonusesMessage <- "bonuses";
VisualMessage <- "visual";
SoundMessage <- "sound";
NoticeMessage <- "notice";

function fakeCatalog() {
    CSharpProtocol.handlers[ItemCatalogMessage]({
        first = true,
        items = ["ITFO_APPLE", "ITPO_HEALTH_01", "ITPO_HEALTH_02", "ITMI_LUTE"],
        titles = ["", "", "", "Lutnia barda"],
        lines = [
            "Zdrowie|+3",
            "Zdrowie|+50\n" + uiPl("Sytość|1 min\nZdrowie +2/s|"),
            "Zdrowie|+70",
            "Natchnienie|5 min",
        ],
        health = [3, 50, 70, 0],
        mana = [0, 0, 0, 0],
        usable = [true, true, true, true],
        values = [-1, -1, -1, -1],
    });
}

function fakeBonuses() {
    CSharpProtocol.handlers[BonusesMessage]({
        items = ["ITPO_SPEED", "ITFO_BEER", ""],
        icons = ["Speed", "Drink", "Music"],
        names = ["Przyspieszenie", "Upojenie", "Natchnienie"],
        parts = ["", "Strength|+9|1\nDexterity|-15|0\nShield|-15%|1", "Dexterity|+5|1\nMana|+0.5/s|1"],
        millis = [298000, 61500, 900],
        stacks = [1, 3, 1],
        harmful = [false, true, false],
    });
}
CraftStationsMessage <- "craft.stations";
CraftOpenMessage <- @(scheme) ({ station = scheme });
CraftMessage <- "craft";
CraftRequestMessage <- @(recipe, amount, posed) ({ craft = recipe, amount = amount, posed = posed });
useClosestMobQueued <- @(id, scheme, state) FakeGame.sent.append({ mobScheme = scheme, mobState = state });
CraftProgressMessage <- "craft.progress";
FieldSoilMessage <- "field.soil";
VOB_MOB_INTER <- 77;
VOB_ITEM <- 78;

class FakeSpot {
    x = 0.0;
    y = 0.0;
    z = 0.0;

    constructor(east, north) {
        x = east;
        z = north;
    }

    function getTranslation() {
        return this;
    }

    function getAtVector() {
        return { x = 0.0, y = 0.0, z = 1.0 };
    }
}

class FakePointer {
    address = "";

    constructor(address) {
        this.address = address;
    }

    function _typeof() {
        return "userpointer";
    }

    function _tostring() {
        return "(userpointer : 0x" + address + ")";
    }

    function tostring() {
        throw "the index 'tostring' does not exist";
    }
}

NoMob <- FakePointer("00000000");
FakeGame.mob = NoMob;

class MobInter {
    scemeName = "";
    useWithItem = "ITMISWORDRAWHOT";
    matrix = null;
    optimalPositions = null;

    constructor(scheme) {
        scemeName = scheme;
        matrix = FakeSpot(0.0, 100.0);
        optimalPositions = [
            { distance = false, matrix = FakeSpot(900.0, 0.0) },
            { distance = false, matrix = FakeSpot(50.0, 30.0) },
        ];
    }
}

setPlayerPosition <- function(id, x, y, z) {
    FakeBody.moved <- { x = x, y = y, z = z };
};

MissionsRequestMessage <- @(open) ({ journal = open });
MissionsMessage <- "missions";
StaminaMessage <- "stamina";
MissionProgressMessage <- "mission.progress";
MissionAbandonMessage <- @(mission) ({ abandon = mission });

function fakeMissions(have = 7) {
    CSharpProtocol.handlers[MissionsMessage]({
        ids = ["MIS_LOBART_TURNIPS", "wolves", "pan"],
        titles = ["Rzepa z pola Lobarta", uiPl("Wilki przy zagrodzie"), "Patelnia"],
        givers = ["Lobart", "Maleth", "Hilda"],
        texts = [
            uiPl("Lobart płaci za robotę na polu. Mam zebrać dwadzieścia rzep z grządek przy stodole i przynieść mu je."),
            uiPl("Coś porywa owce. Trzeba przynieść skóry na dowód."),
            uiPl("Hilda ma nową patelnię."),
        ],
        goals = ["ITPL_BEET|Rzepa|" + have + "|20", uiPl("ITAT_WOLFFUR|Wilcza skóra|0|3\nITFO_BEER|Piwo|1|1"), ""],
        rewards = [uiPl("Nagroda: złoto x30, handel: Farma Lobarta"), "", ""],
        done = [false, false, true],
    });
}

function fakeCraft(known = true) {
    CSharpProtocol.handlers[CraftMessage]({
        station = uiPl("Kowadło"),
        unknown = 2,
        recipes = known ? ["dagger", "sword", "short"] : [],
        items = known ? ["ITMW_1H_VLK_DAGGER", "ITMW_1H_COMMON_01", "ITMW_SHORTSWORD3"] : [],
        titles = known ? ["Sztylet", "Miecz", uiPl("Krótki miecz")] : [],
        amounts = known ? [1, 1, 1] : [],
        millis = known ? [6000, 14000, 10000] : [],
        needs = known ? [
            "ITMISWORDRAWHOT|" + uiPl("Rozgrzana stal") + "|1|4",
            "ITMISWORDRAWHOT|" + uiPl("Rozgrzana stal") + "|3|4\nITMI_PITCH|" + uiPl("Smoła") + "|1|0",
            "ITMISWORDRAWHOT|" + uiPl("Rozgrzana stal") + "|2|4",
        ] : [],
        obstacles = known ? ["", "", uiPl("Wymagane: Siła 10.")] : [],
    });
}

CharacterRequestMessage <- @(open) ({ character = open });
CharacterMessage <- "character";
DescriptionSaveMessage <- @(text) ({ description = text });
DescriptionRequestMessage <- @(player) ({ describe = player });
MeetRequestMessage <- @(player) ({ meet = player });
DescriptionMessage <- "description";

function fakeCharacter(known = true) {
    CSharpProtocol.handlers[CharacterMessage]({
        description = known ? uiPl("Wysoki, chudy, z blizną przez lewy policzek.\nPachnie dymem i końmi.") : "",
        guild = known ? "Farma Lobarta" : "",
        home = known ? "Farma Lobarta" : "",
        calling = known ? "Parobek" : "",
        perks = known ? ["Kondycja: +20", uiPl("Zmęczenie przy zbieraniu: -30%")] : [],
        playMinutes = known ? 754 : 12,
        unknownRecipes = known ? 36 : 39,
        recipeNames = known ? ["Sztylet", "Miecz", uiPl("Mikstura leczenia")] : [],
        recipeItems = known ? ["ITMW_1H_VLK_DAGGER", "ITMW_1H_COMMON_01", "ITPO_HEALTH_01"] : [],
        recipeAmounts = known ? [1, 1, 2] : [],
        recipeStations = known ? [uiPl("Kowadło"), uiPl("Kowadło"), uiPl("Stół alchemiczny")] : [],
        recipeNeeds = known ? [
            "Rozgrzana stal x1",
            uiPl("Rozgrzana stal x3, Smoła x1"),
            uiPl("Ziele lecznicze x2, Rdest polny x1, Fiolka laboratoryjna x1"),
        ] : [],
    });
}

PlacesMessage <- "places";
PlaceUseMessage <- @(id) ({ place = id });
LifeWindowMessage <- "life.window";
ExchangeInviteMessage <- "exchange.invite";
ExchangeMessage <- "exchange";
ExchangeAskMessage <- @(player) ({ exchangeAsk = player });
ExchangeReplyMessage <- @(isAccepted) ({ exchangeReply = isAccepted });
ExchangeOfferMessage <- @(item, amount) ({ exchangeItem = item, amount = amount });
ExchangeAgreeMessage <- @(version, hasAgreed) ({ exchangeVersion = version, hasAgreed = hasAgreed });
ExchangeLeaveMessage <- @() ({ exchangeLeave = true });

function fakeExchange(changes = null) {
    local message = {
        player = 1,
        version = 4,
        haveAgreed = false,
        hasPartnerAgreed = true,
        given = ["ITMI_GOLD", "ITPO_HEALTH_01"],
        givenAmounts = [100, 2],
        received = ["ITMW_1H_COMMON_01", "ITRW_ARROW", "ITMI_GOLD"],
        receivedTitles = ["Miecz", uiPl("Strzała"), uiPl("Złoto")],
        receivedAmounts = [1, 40, 25],
        left = FakeGame.items.map(@(item) item.instance).filter(@(i, item) item != "ITMI_GOLD").append("ITMI_GOLD"),
        leftAmounts = FakeGame.items.filter(@(i, item) item.instance != "ITMI_GOLD").map(@(item) item.amount).append(320),
    };

    if (changes != null) {
        foreach (key, value in changes) {
            message[key] = value;
        }
    }

    CSharpProtocol.handlers[ExchangeMessage](message);
}
LifeActionMessage <- @(window, action, key, values) ({ lifeWindow = window, action = action, key = key, values = values });
LifeMessage <- "life";
CompanyRequestMessage <- @() ({ company = true });
ShrineMessage <- @() ({ shrine = true });
FaithMessage <- "faith";
FaithActionMessage <- @(action) ({ faithAction = action });

function fakeShrine(style, follows = "Innos", millis = 0) {
    local gods = {
        Innos = ["Innos", uiPl("Bóg ognia i światła"), uiPl("Płomień oświetla drogę tym, którzy stoją po stronie prawa i porządku."),
            [uiPl("Światło Innosa"), uiPl("Święty gniew"), "Tarcza wiary", "Wybraniec Innosa"]],
        Adanos = ["Adanos", uiPl("Bóg wody i równowagi"), uiPl("Woda zmywa winy i godzi zwaśnionych. Szukaj środka, a znajdziesz spokój."),
            [uiPl("Spokój wód"), uiPl("Równowaga"), uiPl("Uzdrawiające źródło"), uiPl("Strażnik równowagi")]],
        Beliar = ["Beliar", uiPl("Bóg ciemności i śmierci"), uiPl("Ciemność nie pyta o winy. Daje moc każdemu, kto odważy się o nią prosić."),
            [uiPl("Szept ciemności"), "Moc za krew", uiPl("Żniwo dusz"), "Wybraniec Beliara"]],
    };
    local god = gods[style];
    local isFollower = follows == god[0];
    CSharpProtocol.handlers[FaithMessage]({
        name = god[0],
        title = god[1],
        text = god[2],
        style = style,
        follows = follows,
        isFollower = isFollower,
        faith = isFollower ? 42 : 0,
        most = 100,
        prayersLeft = 3,
        stamina = 25,
        prayerMillis = millis,
        blessing = uiPl("Życie +0.5/s, Obrażenia otrzymywane -5% (15 min)"),
        perkNames = god[3],
        perkEffects = [uiPl("Maks. życie +20"), uiPl("Obrażenia zadawane +5%"), uiPl("Obrażenia otrzymywane -8%"), uiPl("Siła +5, Życie +0.3/s")],
        perkFaith = [10, 35, 65, 100],
    });
}

function fakeLife(known = true) {
    CSharpProtocol.handlers[LifeMessage]({
        level = known ? 2 : 0,
        experience = known ? 1900 : 0,
        experienceFrom = known ? 1500 : 0,
        experienceTo = known ? 3000 : 500,
        points = known ? 12 : 0,
        food = known ? 64 : 70,
        isWellFed = true,
        isHungry = false,
        wound = known ? 24 : 0,
        fever = 0,
        fine = known ? 10 : 0,
        wage = known ? 37 : 0,
        horse = known ? "Gniady" : "",
        company = known ? uiPl("Bractwo Rzepy") : "",
        isChilled = known,
        isTired = false,
        faith = known ? "Innos, 42/100" : "",
        isOnDuty = false,
    });
}

function fakeRescueWindow() {
    CSharpProtocol.handlers[LifeWindowMessage]({
        window = "rescue",
        title = "Nieprzytomny",
        text = uiPl("Ta osoba jest nieprzytomna i nie wstanie bez pomocy. Wybierz, czym ją uzdrowić. To chwilę potrwa, więc się nie ruszaj."),
        keys = ["ITPL_HEALTH_HERB_01", "ITPO_HEALTH_ADDON_04"],
        names = [uiPl("Roślina lecznicza"), uiPl("Pełnia życia")],
        notes = ["Wstanie z 100 zdrowia", "Wstanie z 1000 zdrowia"],
        items = ["ITPL_HEALTH_HERB_01", "ITPO_HEALTH_ADDON_04"],
        amounts = [4, 1],
        rowButtons = [uiPl("treat|Uzdrów"), uiPl("treat|Uzdrów")],
        fields = [],
        buttons = [],
    });
}

function fakeStoreWindow(isLocked) {
    CSharpProtocol.handlers[LifeWindowMessage]({
        window = isLocked ? "lock" : "chest",
        title = isLocked ? uiPl("Zamknięta skrzynia") : "Skrzynia",
        text = isLocked
            ? uiPl("Właściciel: Farma Lobarta. Kto z nich cię usłyszy, zaatakuje. Zapadki, które trzymają: 2 z 4. Wytrychy: 5. Zły ruch cofa wszystko do początku.")
            : uiPl("Właściciel: Farma Lobarta. To nie twoje rzeczy. Jeśli ktoś z nich zobaczy, że coś bierzesz, zaatakują."),
        keys = isLocked ? [] : ["in/ITFO_APPLE", "in/ITFO_CHEESE", "in/ITMI_GOLD"],
        names = isLocked ? [] : [uiPl("Jabłko x2"), "Ser x1", uiPl("Złoto x25")],
        notes = isLocked ? [] : ["W skrzyni", "W skrzyni", "W skrzyni"],
        items = isLocked ? [] : ["ITFO_APPLE", "ITFO_CHEESE", "ITMI_GOLD"],
        amounts = isLocked ? [] : [2, 1, 25],
        rowButtons = isLocked ? [] : [uiPl("take|Weź\ntakeall|Wszystko"), uiPl("take|Weź"), uiPl("take|Weź\ntakeall|Wszystko")],
        fields = [],
        buttons = isLocked ? [uiPl("left|W lewo"), uiPl("right|W prawo")] : [],
    });
}

function fakeSheepWindow() {
    CSharpProtocol.handlers[LifeWindowMessage]({
        window = "livestock",
        title = "Owca",
        text = uiPl("Właściciel: Farma Lobarta. Wygląda na głodną. Zabić ją może tylko ich przyjaciel. Każdego innego zaatakują."),
        keys = ["ITPL_BEET", "ITFO_APPLE"],
        names = ["Rzepa x4", uiPl("Jabłko x6")],
        notes = [uiPl("Masz przy sobie"), uiPl("Masz przy sobie")],
        items = ["ITPL_BEET", "ITFO_APPLE"],
        amounts = [4, 6],
        rowButtons = ["feed|Nakarm", "feed|Nakarm"],
        fields = [],
        buttons = [uiPl("lead|Weź ze sobą"), "kill|Zabij"],
    });
}

function fakeLifeWindow(kind) {
    if (kind == "rescue") {
        fakeRescueWindow();
        return;
    }

    if (kind == "livestock") {
        fakeSheepWindow();
        return;
    }

    if (kind == "lock" || kind == "store") {
        fakeStoreWindow(kind == "lock");
        return;
    }

    local isChest = kind == "chest";
    CSharpProtocol.handlers[LifeWindowMessage]({
        window = kind,
        title = isChest ? "Skrzynia lokatora" : kind == "notice" ? uiPl("Nowe ogłoszenie") : uiPl("Tablica ogłoszeń"),
        text = kind == "notice" ? uiPl("Nagrodę odkładasz teraz. Czeka, aż zapłacisz temu, kto wykona robotę.") : "",
        keys = isChest ? ["-ITFO_BREAD", "+ITMI_GOLD"] : kind == "notice" ? [] : ["1", "2"],
        names = isChest ? ["Chleb x3", uiPl("Złoto x120")] : kind == "notice" ? [] : [uiPl("Szukam kogoś na wilki"), uiPl("Kupię węgiel")],
        notes = isChest ? ["W skrzyni", uiPl("Masz przy sobie")] : kind == "notice" ? [] : [
            uiPl("Trzy sztuki pod lasem, na południe od farmy. Sam nie idę.\nDiego. Nagroda: 50 szt. złota. Zlecenie wzięte: Edgar."),
            uiPl("Każdą ilość, byle suchy.\nHarad. Bez nagrody."),
        ],
        items = isChest ? ["ITFO_BREAD", "ITMI_GOLD"] : kind == "notice" ? [] : ["", ""],
        amounts = isChest ? [3, 120] : kind == "notice" ? [] : [0, 0],
        rowButtons = isChest ? [uiPl("take|Weź\ntakeall|Wszystko"), uiPl("put|Włóż\nputall|Wszystko")] : kind == "notice" ? [] : ["giveup|Zrezygnuj", uiPl("take|Weź")],
        fields = kind == "notice" ? [uiPl("Tytuł|60"), "Co jest do zrobienia|400", uiPl("Nagroda w złocie|6")] : [],
        buttons = isChest ? [] : kind == "notice" ? ["pin|Przybij", uiPl("back|Wróć")] : [uiPl("write|Nowe ogłoszenie"), "letters|Listy (2)", "company|Bractwo"],
    });
}

InventoryDropMessage <- @(item, amount) ({ item = item, amount = amount });

CSharpProtocol <- {
    handlers = {},

    function on(type, handler) {
        handlers[type] <- handler;
    },

    function send(message) {
        FakeGame.sent.append(message);
    },
};

getEq <- @() clone FakeGame.items;
isPlayerDead <- @(id) id == heroId ? FakeGame.dead : id in FakeGame.people && "dead" in FakeGame.people[id] && FakeGame.people[id].dead;
getPlayerWaterLevel <- @(id) FakeGame.water;
getPlayerWeaponMode <- @(id) FakeGame.weapon;
HUD_HEALTH_BAR <- 0;
HUD_MANA_BAR <- 1;
HUD_SWIM_BAR <- 2;
HUD_FOCUS_BAR <- 3;
HUD_MODE_HIDDEN <- 0;
FakeHud <- {};
setHudMode <- function(type, mode) {
    FakeHud[type] <- mode;
};
getPlayerInteractMob <- @(id) FakeGame.mob;
getFocusNpc <- @() FakeGame.focus;
foreach (i, name in ["Y", "N"]) {
    if (!("KEY_" + name in getroottable())) {
        getroottable()["KEY_" + name] <- 910 + i;
    }
}

if (!("KEY_K" in getroottable())) {
    KEY_K <- 901;
}

if (!("Vec3" in getroottable())) {
    Vec3 <- @(x, y, z) { x = x, y = y, z = z };
}

if (!("getDistance2d" in getroottable())) {
    getDistance2d <- function(x1, z1, x2, z2) {
        return sqrt((x1 - x2) * (x1 - x2) + (z1 - z2) * (z1 - z2));
    };
}

if (!("KEY_W" in getroottable())) {
    KEY_W <- 17;
}

getLogicalKeyBinding <- function(key) {
    if (key == GAME_END) {
        return FakeGame.endKeys;
    }

    if (key == GAME_LAME_HEAL) {
        return [KEY_H];
    }

    if (key == GAME_UP) {
        return [KEY_W];
    }

    if ([GAME_DOWN, GAME_LEFT, GAME_RIGHT, GAME_STRAFELEFT, GAME_STRAFERIGHT, GAME_SMOVE].find(key) != null) {
        return [];
    }

    return key == GAME_LAME_POTION ? [KEY_J] : FakeGame.inventoryKeys;
};

isLogicalKeyDisabled <- @(key) key in FakeGame.disabledKeys && FakeGame.disabledKeys[key];

setLogicalKeyBinding <- function(key, keys) {
    FakeGame.endKeys = keys;
};

disableLogicalKey <- function(key, on) {
    FakeGame.disabledKeys[key] <- on;
};

equipItem <- function(id, item) {
    if (FakeGame.equipWorks) {
        item.flags = item.flags | ITEM_FLAG_ACTIVE;
    }

    return FakeGame.equipWorks;
};

unequipItem <- function(id, item) {
    item.flags = item.flags & ~ITEM_FLAG_ACTIVE;
    return true;
};

function fakeSpells() {
    return FakeGame.items.filter(@(i, item) (item.mainflag & ITEM_CAT_RUNE) != 0 && (item.flags & ITEM_FLAG_ACTIVE) != 0);
}

getPlayerSpell <- function(id, place) {
    local spells = fakeSpells();
    return place < spells.len() ? spells[place] : null;
};

getPlayerMeleeWeapon <- @(id) fakeWorn(ITEM_CAT_NF);
getPlayerRangedWeapon <- @(id) fakeWorn(ITEM_CAT_FF);

useItemQueued <- function(id, item) {
    FakeGame.used.append(item.instance);
};

function fakeWorn(bits, index = 0) {
    foreach (item in FakeGame.items) {
        local worn = (item.flags & ITEM_FLAG_ACTIVE) != 0;
        if (worn && ((item.mainflag | item.flags) & bits) != 0 && index-- == 0) {
            return item;
        }
    }

    return null;
}

getPlayerArmor <- @(id) fakeWorn(ITEM_CAT_ARMOR);
getPlayerBelt <- @(id) fakeWorn(ITEM_FLAG_BELT);
getPlayerAmulet <- @(id) fakeWorn(ITEM_FLAG_AMULET);
getPlayerRing <- @(id, hand) fakeWorn(ITEM_FLAG_RING, hand == HAND_LEFT ? 0 : 1);
getPlayerStrength <- @(id) 160;
getPlayerDexterity <- @(id) 110;
getPlayerMagicLevel <- @(id) 2;
getPlayerSkillWeapon <- @(id, skill) 30;

FakeSymbols <- { SPL_COST_FIREBOLT = 5 };
Daedalus <- {
    function symbol(name) {
        if (!(name in FakeSymbols)) {
            return null;
        }

        return {
            getValue = @() FakeSymbols[name],
            function setValue(value) {
                FakeSymbols[name] = value;
            },
        };
    }
};

function fakeInventory() {
    local value = uiPl("Wartość:");

    local items = [
        FakeItem("ITFO_APPLE", uiPl("Jabłko"), ITEM_CAT_FOOD, 0, 6, [["Leczenie:", 3], [value, 8]]),
        FakeItem("ITMI_GOLD", tr("Gold"), ITEM_CAT_NONE, 0, 150, [[value, 150]]),
        FakeItem("ITMW_1H_VLK_DAGGER", "Sztylet", ITEM_CAT_NF, 0, 1, [
            [uiPl("Obrażenia:"), 5],
            [uiPl("Wymagana siła:"), 5],
            [tr("One-handed weapon"), 0],
            [value, 7],
        ]),
        FakeItem("ITRW_BOW_L_01", uiPl("Krótki łuk"), ITEM_CAT_FF, ITEM_FLAG_ACTIVE, 1, [[value, 75]]),
        FakeItem("ITRW_ARROW", uiPl("Strzała"), ITEM_CAT_MUN, 0, 30, [[value, 1]]),
        FakeItem("ITAR_VLK_L", uiPl("Strój mieszczanina"), ITEM_CAT_ARMOR, ITEM_FLAG_ACTIVE),
        FakeItem("ITRI_HP_01", uiPl("Pierścień życia"), ITEM_CAT_MAGIC, ITEM_FLAG_RING),
        FakeItem("ITSC_LIGHT", uiPl("Światło"), ITEM_CAT_RUNE, 0, 3),
        FakeItem("ITPO_HEALTH_01", "Esencja lecznicza", ITEM_CAT_POTION, 0, 5, [["Bonus HP", 50]]),
        FakeItem("ITWR_MAP_NEWWORLD", "Mapa Khorinis", ITEM_CAT_DOCS),
        FakeItem("ITMI_LUTE", "Lutnia", ITEM_CAT_NONE, 0, 1, null, "LUTE"),
    ];

    items[0].value = 8;
    items[2].damage = 5;
    items[2].condition = [4, 5];
    items[5].protection = 10;
    return items;
}

function fakePerson(id, nick, near = true) {
    FakeGame.people[id] <- {
        name = nick,
        color = [255, 255, 255],
        near = near,
        position = { x = id * 100.0, y = 0.0, z = 0.0 },
    };

    fire("onPlayerCreate", id);
}

function fakeIdentity(id, key) {
    local look = id in FakeLooks ? FakeLooks[id] : null;
    CSharpProtocol.handlers[PlayerIdentityMessage]({
        player = id,
        key = key,
        head = look != null ? look.headModel : "",
        face = look != null ? look.headTxt : 0,
    });
}

function fakeLeave(id) {
    fire("onPlayerDestroy", id);
    delete FakeGame.people[id];
}

getMaxSlots <- @() 8;
FakeLooks <- {};
FakePings <- {};
// The game knows the look of streamed players only.
getPlayerVisual <- @(id) id in FakeLooks && isPlayerStreamed(id) == true ? FakeLooks[id] : null;
getPlayerPing <- @(id) id in FakePings ? FakePings[id] : -1;

function fakeFace(id, face, model = "Hum_Head_Bald") {
    FakeLooks[id] <- { bodyModel = "Hum_Body_Naked0", bodyTxt = 1, headModel = model, headTxt = face, teethTxt = 0, skinColor = 0 };
    local person = playersGet(id);
    if (person != null && person.identified()) {
        fakeIdentity(id, person.key);
    }
}
isPlayerCreated <- @(id) id == heroId || id in FakeGame.people;
isPlayerStreamed <- @(id) id in FakeGame.people ? FakeGame.people[id].near : null;
getPlayerName <- @(id) id in FakeGame.people ? FakeGame.people[id].name : null;
getPlayerPosition <- @(id) id in FakeGame.people ? FakeGame.people[id].position : null;
FakeBody <- { health = 100, mana = 10, slots = {}, effects = [], sounds = [] };

getPlayerHealth <- @(id) FakeBody.health;
getPlayerMana <- @(id) FakeBody.mana;
getPlayerMaxMana <- @(id) 10;
getPlayerPtr <- @(id) id;
Item <- @(instance) FakeItem(instance, instance, 0);

FakeProjector <- { last = null };

FakeProps <- [];

class Vob {
    bbox3dWorld = null;
    physicsEnabled = true;
    matrix = null;
    place = null;

    function addToWorld() { FakeProps.append(this); }
    function removeFromWorld() { FakeProps.remove(FakeProps.find(this)); }
    function setPosition(x, y, z) { place = { x = x, y = y, z = z }; }

    constructor(pointer) {
        matrix = { setRightVector = @(v) null, setUpVector = @(v) null, setAtVector = @(v) null };
        bbox3dWorld = { mins = { x = 100.0, y = 0.0, z = 200.0 }, maxs = { x = 140.0, y = 60.0, z = 240.0 } };
    }
}

class FakeBuiltVob extends Vob {
    model = "";
    turned = 0.0;
    scaled = 1.0;
    cdStatic = false;
    cdDynamic = false;
    ignoredByTraceRay = false;
    visualAlpha = 1.0;
    visual = null;

    constructor(pointer) {
        base.constructor(pointer);
        model = pointer;
        visual = { neverDies = false, dontKillWhenDone = false };
    }

    function setRotation(x, y, z) { turned = y; }
    function setScale(x, y, z) { scaled = x; }

    // A box from 30 below the middle to 50 above it, 80 wide.
    function setPosition(x, y, z) {
        place = Vec3(x, y, z);
        bbox3dWorld = { mins = { x = x - 40.0, y = y - 30.0, z = z - 40.0 }, maxs = { x = x + 40.0, y = y + 50.0, z = z + 40.0 } };
    }

    function getPosition() { return place; }
}

class FakeBuiltMob extends FakeBuiltVob {
    name = "";
    npcsCurrent = 0;
    fireSlot = "";
    fireVobtreeName = "";
}

foreach (kind in ["MobBed", "MobDoor", "MobFire", "MobLadder", "MobSwitch", "MobWheel"]) {
    getroottable()[kind] <- class extends FakeBuiltMob {};
}

BuiltMessage <- "built";

class Projector3d {
    position = null;
    onUpdate = null;
    onVisibilityChange = null;

    constructor(x, y, z, distance) {
        position = {
            x = x,
            y = y,
            z = z,
            function set(newX, newY, newZ) {
                this.x = newX;
                this.y = newY;
                this.z = newZ;
            },
        };
        FakeProjector.last = this;
    }
}

getFocusVob <- @() 1;

FakeWorker <- { id = 7, streamed = false, hosted = true, animation = "S_RUN", item = null, held = null, state = 0, played = [] };

getStreamedPlayers <- @() FakeWorker.streamed ? [heroId, FakeWorker.id] : [heroId];
isRemoteNpc <- @(id) id == FakeWorker.id;
isNpcHosted <- @(id) FakeWorker.hosted;
stopAni <- function(id, animation) {
    FakeWorker.stopped <- animation;
};

playAni <- function(id, animation) {
    FakeWorker.played.append(animation);
    FakeWorker.animation = animation;
};

class Npc {
    bbox3dWorld = null;

    function _get(name) {
        if (name == "interactItem") {
            return FakeWorker.item;
        }

        throw null;
    }

    function _set(name, value) {
        FakeWorker.state = value;
    }

    function getSlotItem(slot) {
        return slot == "ZS_RIGHTHAND" ? FakeWorker.held : null;
    }

    function setInteractItem(item) {
        FakeWorker.item = item;
    }

    function isInInv(item) {
        return null;
    }

    function putInInv(item) {
        FakeWorker.kept <- item;
    }

    constructor(pointer) {
        bbox3dWorld = { mins = { x = 0.0, y = -90.0, z = 0.0 }, maxs = { x = 0.0, y = 85.0, z = 0.0 } };
    }

    function putInSlot(slot, item, inInventory) {
        FakeBody.slots[slot] <- item.instance;
    }

    function removeFromSlot(slot, drop, killEffect) {
        if (slot == "ZS_RIGHTHAND" && FakeWorker.held != null) {
            FakeWorker.held = null;
            return;
        }

        delete FakeBody.slots[slot];
    }
}

addEffect <- function(id, effect) {
    FakeBody.effects.append(id + effect);
    return true;
};

removeEffect <- function(id, effect) {
    local at = FakeBody.effects.find(id + effect);
    if (at != null) {
        FakeBody.effects.remove(at);
    }

    return at != null;
};

class Sound3d {
    file = "";
    target = -1;

    constructor(name) {
        file = name;
    }

    function setTargetPlayer(id) {
        target = id;
    }

    function play() {
        FakeBody.sounds.append(this);
    }

    function stop() {
        FakeBody.sounds.remove(FakeBody.sounds.find(this));
    }

    function isPlaying() {
        return FakeBody.sounds.find(this) != null;
    }
}
getPlayerMaxHealth <- @(id) 100;

setPlayerName <- function(id, name) {
    FakeGame.people[id].name = name;
};

getPlayerColor <- function(id) {
    local color = FakeGame.people[id].color;
    return { r = color[0], g = color[1], b = color[2] };
};

setPlayerColor <- function(id, r, g, b) {
    needInt(r, g, b);
    FakeGame.people[id].color = [r, g, b];
};

callEvent <- function(event, ...) {
    fire.acall([getroottable(), event].extend(vargv));
};

FakeChat <- { text = "", sent = [], gestures = 0, animation = "S_RUN", unconscious = false };

chatInputOpen <- function() {
    Fake.chatOpen = true;
};

chatInputSetText <- function(text) {
    FakeChat.text = text;
};

chatInputSend <- function() {
    if (!Fake.chatOpen) {
        throw "chatInputSend przy zamknietym polu";
    }

    Fake.chatOpen = false;
    FakeChat.sent.append(FakeChat.text);
};

playGesticulation <- function(id) {
    FakeChat.gestures++;
};

getPlayerAni <- @(id) id == FakeWorker.id ? FakeWorker.animation : FakeChat.animation;
isPlayerUnconscious <- @(id) FakeChat.unconscious;

FakeMenu <- { active = "", exits = 0, sound = 0.8, sight = 1.0 };

getActiveMenu <- @() FakeMenu.active;
getSoundVolume <- @() FakeMenu.sound;
getSightFactor <- @() FakeMenu.sight;

setSoundVolume <- function(value) {
    FakeMenu.sound = value;
};

setSightFactor <- function(value) {
    FakeMenu.sight = value;
};

exitGame <- function() {
    FakeMenu.exits++;
};

function fakeSpeech() {
    return FakeGame.sent.filter(@(i, message) typeof message == "table" && "mode" in message);
}

function fakeRelations() {
    CSharpProtocol.handlers[RelationsMessage]({
        guild = "Farmer",
        placeNames = ["Farma Lobarta", "Khorinis", uiPl("Łowcy"), "Bandyci"],
        placeKinds = ["farm", "city", "camp", "camp"],
        placeScores = [46, 0, -24, -72],
        placeAttitudes = ["friend", "neutral", "cold", "hostile"],
        npcNames = ["Vino", "Pablo", "Egill"],
        npcLabels = ["Parobek", uiPl("Strażnik"), "Rolnik"],
        npcPlaces = ["Farma Lobarta", "Khorinis", "Khorinis"],
        npcScores = [58, 6, -40],
        npcAttitudes = ["friend", "neutral", "attack"],
        personNames = ["Bennet", uiPl("Gęś")],
        personRelations = ["friend", "rival"],
        personNotes = ["Kowal z farmy Onara", ""],
    });
}

FakeStage <- { visual = null, scale = null, fatness = null, alpha = 1.0, overlays = [], frozen = false, angle = 180.0 };

Camera <- {
    modeChangeEnabled = true,
    movementEnabled = true,
    position = null,
    rotation = null,
    function setPosition(x, y, z) {
        position = { x = x, y = y, z = z };
    },
    function setRotation(x, y, z) {
        rotation = { x = x, y = y, z = z };
    },
    function getFOV() {
        return { x = 90.0, y = 60.0 };
    },
};

setPlayerVisual <- @(id, body, skin, head, face) FakeStage.visual = [body, skin, head, face];
setPlayerScale <- @(id, x, y, z) FakeStage.scale = y;
setPlayerFatness <- @(id, fatness) FakeStage.fatness = fatness;
setPlayerVisualAlpha <- @(id, alpha) FakeStage.alpha = alpha;
applyPlayerOverlay <- @(id, overlay) FakeStage.overlays.append(overlay);
removePlayerOverlay <- @(id, overlay) FakeStage.overlays.clear();
setFreeze <- @(on) FakeStage.frozen = on;
getPlayerAngle <- @(id) FakeStage.angle;

setTime <- function(hour, minute, day = 0) {
    FakeClock.hour = hour;
    FakeClock.min = minute;
};

LobbyMessage <- "lobby.open";
AccountReplyMessage <- "lobby.account";
CharactersMessage <- "lobby.characters";
CharacterReplyMessage <- "lobby.reply";
WorldEnteredMessage <- "lobby.entered";
AccountTokenMessage <- "lobby.token";
AccountMessage <- @(kind, login, proof, code, remember) ({
    kind = kind,
    login = login,
    proof = proof,
    code = code,
    remember = remember,
});
CharacterCreateMessage <- @(onlyCheck, key, name, female, skin, head, face, height, build) ({
    onlyCheck = onlyCheck,
    key = key,
    name = name,
    look = { female = female, skin = skin, head = head, face = face, height = height, build = build },
});
CharacterChooseMessage <- @(key) ({ choose = key });
LogoutMessage <- @(token) ({ logout = token });

function fakeLobby() {
    local faces = [];
    for (local face = 58; face < 120; face++) {
        faces.append(face);
    }

    local light = "";
    foreach (face in faces) {
        light += (light == "" ? "" : ",") + face;
    }

    CSharpProtocol.handlers[LobbyMessage]({
        maleHeads = ["HUM_HEAD_BALD", "HUM_HEAD_FATBALD", "HUM_HEAD_FIGHTER", "HUM_HEAD_PONY", "HUM_HEAD_THIEF", "HUM_HEAD_PSIONIC"],
        femaleHeads = ["HUM_HEAD_BABE", "HUM_HEAD_BABE1", "HUM_HEAD_BABE4", "HUM_HEAD_BABE6", "HUM_HEAD_BABE8", "HUM_HEAD_BABEHAIR"],
        tones = [
            "0|0|Blada|41,42,43,44,45",
            "0|1|Jasna|" + light,
            uiPl("0|2|Śniada|120,121,122"),
            "0|3|Ciemna|129,130,131",
            "1|5|Jasna|137,138,140",
            "1|7|Ciemna|142,157",
        ],
        limits = [92, 108, -60, 140],
    });
}

function fakeCharacters(count = 2) {
    CSharpProtocol.handlers[CharactersMessage]({
        login = "edgar",
        limit = 4,
        keys = ["k1", "k2"].slice(0, count),
        names = ["Edgar", uiPl("Dawny Żuraw")].slice(0, count),
        times = ["12 godz. w grze", "3 godz. w grze"].slice(0, count),
        females = [false, false].slice(0, count),
        skins = [1, 0].slice(0, count),
        heads = ["HUM_HEAD_PONY", ""].slice(0, count),
        faces = [75, 0].slice(0, count),
        heights = [104, 100].slice(0, count),
        builds = [20, 0].slice(0, count),
    });
}

NpcOutfitMessage <- "npc.outfit";
PrologueMessage <- "prologue";
PrologueDoneMessage <- @(home, calling) ({ home = home, calling = calling });

function fakePrologue() {
    CSharpProtocol.handlers[PrologueMessage]({
        captain = "Sir Aldric",
        greeting = [uiPl("Spokojnie. Już po nich. Nic ci nie jest?"), uiPl("Zanim ruszymy, muszę wiedzieć, kogo wiozę.")],
        askHome = uiPl("Skąd jesteś?"),
        homeAnswers = [uiPl("Z farmy Lobarta, pod miastem."), "Z miasta. Z Khorinis.", uiPl("Z klasztoru. Służę Innosowi.")],
        homeReplies = ["Od Lobarta? Znam.", uiPl("Mieszczuch, i to za murami po zmroku."), uiPl("Sługa Innosa.")],
        homeNotes = [uiPl("Należysz do: Rolnicy\nReputacja: Farma Lobarta +20, Farma Akila +10\nKondycja +20\nZbieranie męczy o 30% mniej"), "Reputacja: Khorinis +20", ""],
        askCalling = uiPl("A kim ty właściwie jesteś?"),
        callingAnswers = [uiPl("Pracuję w polu."), uiPl("Uczę się kowalstwa.")],
        callingReplies = [uiPl("Widać po rękach."), uiPl("Kowal zawsze się przyda.")],
        callingNotes = [uiPl("Dostajesz: Strój farmera, Grabie, Chleb x3, Jabłko x5, Złoto x20\nSiła +2"), ""],
        farewell = [uiPl("Dobrze. Wsiadaj.")],
    });
}

foreach (i, name in ["STAT_POLY", "POLY_IGNORE_TRANSP", "VOB_BBOX", "VOB_IGNORE_NO_CD_DYN", "VOB_IGNORE_CHARACTER"]) {
    getroottable()["TRACERAY_" + name] <- 1 << i;
}

TRACERAY_VOB_IGNORE_PROJECTILES <- 1 << 5;

GameWorld <- { traceRayFirstHit = @(from, ray, flags) null };
