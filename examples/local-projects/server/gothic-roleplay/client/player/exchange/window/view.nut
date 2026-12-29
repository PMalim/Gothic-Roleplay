// The trade window: both people with their offers, and the things of the hero below.
ExchangeRefresh <- 400;

class ExchangeView {
    message = null;
    mine = null;
    theirs = null;
    belongings = null;
    note = null;
    agreeButton = null;
    refreshAt = 0;
    shownPerson = -1;
    // The other side has changed the offer after the hero agreed.
    isWarned = false;

    constructor(window) {
        local view = this;
        local card = window.add(UiCard({
            w = 820,
            padding = 20,
            gap = 10,
            scroll = "none",
            responsive = {
                medium = { w = 740, padding = 18, gap = 8 },
                small = { w = 670, padding = 14, gap = 6 },
            },
        }));

        local sides = card.add(UiRow({ gap = 28, scroll = "none" }));
        theirs = ExchangePerson(this, sides, false);
        mine = ExchangePerson(this, sides, true);
        card.add(UiOrnament({ mark = UiTheme.texCoins, markSize = 18 }));
        belongings = ExchangeBelongings(this, card);
        card.add(UiOrnament());
        note = card.add(UiText({ align = "center", color = UiTheme.flatDim }));

        local owner = window.weakref();
        local buttons = card.add(UiRow({ gap = 10, scroll = "none" }));
        agreeButton = buttons.add(UiFlatButton({ text = tr("I agree"), h = 34, flex = 1, onClick = @(button) view.agree() }));
        buttons.add(UiFlatButton({
            text = tr("Break off the trade"),
            h = 34,
            flex = 1,
            tag = owner,
            onClick = @(button) button.tag.close(),
        }));
    }

    function show(state) {
        local before = message;
        message = state;
        if (before != null && before.version != state.version) {
            isWarned = before.haveAgreed && !state.haveAgreed && exchangeSignature(exchangeReceived(before)) != exchangeSignature(exchangeReceived(state));
        }

        showPeople();
        refresh();
    }

    function showPeople() {
        if (shownPerson == message.player) {
            return;
        }

        local partner = playersGet(message.player);
        shownPerson = message.player;
        theirs.showPerson(partner != null ? partner : PlayerPerson(message.player));
        mine.showPerson(playersHero());
    }

    function refresh() {
        refreshAt = getTickCount() + ExchangeRefresh;
        if (message == null) {
            return;
        }

        local given = exchangeGiven(message);
        theirs.show(exchangeReceived(message), message.hasPartnerAgreed);
        mine.show(given, message.haveAgreed);
        belongings.show(exchangeLeft(message), exchangeGoldOf(given));

        local isEmpty = message.given.len() == 0 && message.received.len() == 0;
        agreeButton.set({
            text = message.haveAgreed ? tr("Take the consent back") : tr("I agree"),
            active = message.haveAgreed,
            enabled = !isEmpty,
        });
        note.set({ text = noteText(isEmpty), color = isWarned ? PlayerBonusHarmful : UiTheme.flatDim });
    }

    function noteText(isEmpty) {
        if (isWarned) {
            return tr("The other side has changed the offer. Look at it again before you agree.");
        }

        if (isEmpty) {
            return tr("Add things or gold. Nothing changes hands until both agree.");
        }

        if (message.haveAgreed) {
            return tr("Waiting for the other side.");
        }

        return message.hasPartnerAgreed
            ? tr("The other side agrees. The rest is up to you.")
            : tr("Every change takes both consents back.");
    }

    function given(instance) {
        foreach (i, item in message.given) {
            if (item.toupper() == instance.toupper()) {
                return message.givenAmounts[i];
            }
        }

        return 0;
    }

    function add(instance, amount) {
        offer(instance, given(instance) + amount);
    }

    function offer(instance, amount) {
        if (message != null) {
            CSharpProtocol.send(ExchangeOfferMessage(instance, amount));
        }
    }

    function agree() {
        if (message != null && agreeButton.isEnabled()) {
            isWarned = false;
            CSharpProtocol.send(ExchangeAgreeMessage(message.version, !message.haveAgreed));
        }
    }
}
