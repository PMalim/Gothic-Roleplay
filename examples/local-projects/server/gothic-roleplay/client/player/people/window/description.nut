// How another player looks.
Ui.view("player.description", function(data) {
    local window = menuWindow();
    local shown = data != null ? data : { name = "", text = "" };
    local card = window.add(UiCard({ w = 460, padding = 22, gap = 10, scroll = "none" }));

    card.add(UiText({ text = shown.name, align = "center", color = UiTheme.flatTitle }));
    card.add(UiOrnament());

    local isEmpty = shown.text == "";
    local page = card.add(UiPanel({ h = 260 }));
    page.add(UiText({
        text = isEmpty ? tr("Nothing about this person catches your eye.") : shown.text,
        wrap = true,
        color = isEmpty ? UiTheme.flatDim : UiTheme.flatText,
    }));

    card.add(UiOrnament());
    menuBackButton(card.add(UiRow()), window);
    return window;
});

function personDescriptionShow(id, text) {
    local person = playersGet(id);
    if (person != null && !Ui.isOpen()) {
        Ui.open("player.description", { name = person.name(), text = text });
    }
}
