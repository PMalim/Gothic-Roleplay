// The window at a shrine: faith, gifts, prayer and buttons.
class ShrineView {
    window = null;
    message = null;
    look = null;
    sign = null;
    bar = null;
    prayer = null;
    startedAt = 0;
    asked = false;

    constructor(owner) {
        window = owner.weakref();
    }

    function show(next) {
        message = next;
        look = shrineLook(message.style);
        startedAt = getTickCount();
        asked = false;
        build();
    }

    function build() {
        local owner = window;
        owner.clear();
        prayer = null;
        local card = owner.add(ShrineCard({ look = look, w = 460, padding = 14, gap = 8, scroll = "none" }));
        addHead(card);
        card.add(UiText({ text = message.text, wrap = true, color = UiTheme.flatDim }));
        addFaith(card);
        foreach (i, name in message.perkNames) {
            addGift(card, name, message.perkEffects[i], message.perkFaith[i]);
        }

        addPrayer(card);
        addButtons(card);
    }

    function addHead(card) {
        local head = card.add(UiRow({ gap = 14 }));
        sign = head.add(ShrineSign({ look = look, w = 48, h = 48 }));
        local words = head.add(UiPanel({ flex = 1, gap = 0, scroll = "none" }));
        words.add(UiText({ text = message.name, font = UiTheme.fontBig, zoom = 0.8, color = look.bright }));
        words.add(UiText({ text = message.title, color = UiTheme.flatDim }));
    }

    function addFaith(card) {
        local line = card.add(UiRow({ gap = 8 }));
        line.add(UiText({ text = faithText(), flex = 1, color = UiTheme.flatText }));
        if (message.isFollower) {
            line.add(UiText({ text = message.faith + " / " + message.most, w = 90, align = "right", color = look.bright }));
        }

        bar = card.add(ShrineBar({ look = look, h = 12, value = message.faith, max = message.most, marks = message.perkFaith }));
    }

    function faithText() {
        if (message.isFollower) {
            return tr("Your faith");
        }

        return message.follows == ""
            ? tr("You do not follow any god")
            : tr("You follow another god:") + " " + message.follows;
    }

    function addGift(card, name, effect, faith) {
        local owned = message.isFollower && message.faith >= faith;
        local row = card.add(ShrineGift({ look = look, owned = owned, h = 46, padding = 4, gap = 10, scroll = "none" }));
        row.add(UiText({ text = faith.tostring(), w = 36, align = "center", color = owned ? look.bright : UiTheme.flatDim }));
        local words = row.add(UiPanel({ flex = 1, gap = 0, scroll = "none" }));
        words.add(UiText({ text = name, h = 19, color = owned ? look.bright : UiTheme.flatText }));
        words.add(UiText({ text = effect, h = 19, color = owned ? UiTheme.flatText : UiTheme.flatDim }));
    }

    function addPrayer(card) {
        card.add(UiText({ text = tr("After a prayer:") + " " + message.blessing, wrap = true, color = UiTheme.flatDim }));
        if (message.prayerMillis > 0) {
            prayer = card.add(UiMeter({ h = 8, color = look.bright, value = 0, max = message.prayerMillis }));
        } else if (message.isFollower) {
            card.add(UiText({ text = tr("Stamina for a prayer:") + " " + message.stamina, color = UiTheme.flatDim }));
            card.add(UiText({
                text = message.prayersLeft > 0
                    ? tr("Prayers that will strengthen your faith today:") + " " + message.prayersLeft
                    : tr("Your faith will not grow more today. Prayer still brings the blessing."),
                wrap = true,
                color = UiTheme.flatDim,
            }));
        }
    }

    function addButtons(card) {
        local row = card.add(UiRow({ gap = 8 }));
        if (message.prayerMillis > 0) {
            addButton(row, tr("Stop"), "stop");
            return;
        }

        if (message.isFollower) {
            addButton(row, tr("Pray"), "pray");
            addButton(row, asked ? tr("Lose all faith?") : tr("Abandon"), "abandon");
        } else {
            addButton(row, asked ? tr("Lose the old faith?") : tr("Follow this god"), "follow");
        }

        local owner = window;
        row.add(UiFlatButton({ text = tr("Close"), h = 32, flex = 1, onClick = @(button) owner.close() }));
    }

    function addButton(row, text, action) {
        local view = this.weakref();
        row.add(UiFlatButton({ text = text, h = 32, flex = 2, tag = action, onClick = @(button) view.ref().act(button.tag) }));
    }

    // Faith lost cannot be taken back, so the game asks once more.
    function act(action) {
        local isLoss = action == "abandon" || (action == "follow" && message.follows != "");
        if (isLoss && !asked) {
            asked = true;
            build();
            return;
        }

        CSharpProtocol.send(FaithActionMessage(action));
    }

    function tick() {
        if (prayer == null) {
            return;
        }

        local passed = getTickCount() - startedAt;
        prayer.set({ value = uiMin(message.prayerMillis, passed) });
        sign.set({ power = 0.55 + 0.35 * sin(passed / 350.0) });
    }
}
