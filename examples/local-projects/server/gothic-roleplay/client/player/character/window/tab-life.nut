// Hunger, ailments, cold and sleep, money owed both ways, and what belongs to the character.
class CharacterLifeTab {
    constructor(body, view) {
        local page = body.add(UiPanel({ h = "100%", gap = 12 }));
        addFood(page);

        page.add(UiSeparator({ h = 14 }));
        characterAddRow(page, tr("Wounds"), ailment(PlayerLife.wound));
        characterAddRow(page, tr("Fever"), ailment(PlayerLife.fever));
        characterAddRow(page, tr("Body"), bodyState());
        characterAddRow(page, tr("Pay waiting for you"), gold(PlayerLife.wage));
        characterAddRow(page, tr("Fines"), gold(PlayerLife.fine));
        characterAddRow(page, tr("Faith"), PlayerLife.faith != "" ? PlayerLife.faith : tr("none"));
        characterAddRow(page, tr("Horse"), PlayerLife.horse != "" ? PlayerLife.horse : tr("none"));
        characterAddRow(page, tr("Brotherhood"), PlayerLife.company != "" ? PlayerLife.company : tr("none"));
        page.add(UiFlatButton({
            text = tr("Open the brotherhood (K)"),
            h = 32,
            onClick = @(button) openCompany(),
        }));
    }

    function addFood(page) {
        local column = page.add(UiPanel({ gap = 4, scroll = "none" }));
        local title = column.add(UiRow({ gap = 8 }));
        title.add(UiText({ text = tr("Food"), w = -1, color = UiTheme.flatText }));
        title.add(UiText({ text = lifeFoodState(), flex = 1, align = "right", color = UiTheme.flatText }));
        column.add(UiMeter({ h = 10, color = UiTheme.barStamina, value = PlayerLife.food, max = 100 }));
    }

    function ailment(minutes) {
        return minutes > 0 ? tr("heals in") + " " + minutes + " min" : tr("none");
    }

    function bodyState() {
        if (PlayerLife.isChilled && PlayerLife.isTired) {
            return tr("cold and sleepy");
        }

        if (PlayerLife.isChilled) {
            return tr("cold: find a fire or a roof");
        }

        return PlayerLife.isTired ? tr("sleepy: find a bed") : tr("warm and rested");
    }

    function gold(amount) {
        return amount > 0 ? amount + " " + tr("gold") : tr("none");
    }

    function openCompany() {
        Ui.closeView("player.character");
        CSharpProtocol.send(CompanyRequestMessage());
    }
}
