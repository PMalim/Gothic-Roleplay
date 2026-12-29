// The left Ctrl on a player: give them a name, see what they look like, or trade.
class PersonMeetView {
    window = null;
    person = null;
    nameButton = null;
    lookButton = null;
    tradeButton = null;
    dutyButton = null;

    constructor(owner, shown) {
        window = owner.weakref();
        person = shown;

        local view = this;
        local relation = person.relation();
        local card = owner.add(UiCard({ w = 300, padding = 22, gap = 10, scroll = "none" }));
        card.add(UiText({ text = person.name(), align = "center", color = UiTheme.flatTitle }));
        card.add(UiText({
            text = relation.title,
            align = "center",
            visible = !playerRelationIsStranger(relation.id),
            color = UiTheme.flatText,
        }));
        card.add(UiOrnament());

        lookButton = card.add(UiFlatButton({
            text = tr("Look at the description"),
            h = 36,
            onClick = @(button) view.look(),
        }));
        tradeButton = card.add(UiFlatButton({
            text = exchangeInviteFrom(person.id) ? tr("Accept the trade") : tr("Trade"),
            h = 36,
            onClick = @(button) view.trade(),
        }));
        dutyButton = card.add(UiFlatButton({
            text = tr("Guard duty: fine, arrest"),
            h = 36,
            visible = PlayerLife.isOnDuty,
            onClick = @(button) view.meet(),
        }));
        nameButton = card.add(UiFlatButton({
            text = person.known() ? tr("Change the name or relation") : tr("Give a name"),
            h = 36,
            onClick = @(button) view.giveName(),
        }));
        card.add(UiFlatButton({ text = tr("Cancel"), h = 36, onClick = @(button) view.window.close() }));
    }

    function look() {
        local id = person.id;
        window.close();
        CSharpProtocol.send(DescriptionRequestMessage(id));
    }

    // The other player has to agree first.
    function trade() {
        local id = person.id;
        window.close();
        CSharpProtocol.send(ExchangeAskMessage(id));
    }

    // The server answers with a window: what can be done depends on both players.
    function meet() {
        local id = person.id;
        window.close();
        CSharpProtocol.send(MeetRequestMessage(id));
    }

    function giveName() {
        local shown = person;
        window.close();
        Ui.open("player.person", shown).tag.start();
    }
}

Ui.view("player.meet", function(data) {
    local window = menuWindow();
    window.tag = PersonMeetView(window, data != null ? data : PlayerPerson(-1));
    return window;
});
