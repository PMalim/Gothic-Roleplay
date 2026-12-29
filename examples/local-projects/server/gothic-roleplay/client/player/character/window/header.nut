// Who it is: the portrait, the name and where the character belongs.
function characterAddHeader(parent) {
    local row = parent.add(UiRow({ gap = 16, h = 72, scroll = "none" }));
    row.add(PlayerListHead({ file = playerListFace(playersHero()), own = true, w = 72, h = 72 }));

    local column = row.add(UiPanel({ flex = 1, gap = 6, scroll = "none" }));
    column.add(UiSpacer({ h = 6 }));
    column.add(UiText({ text = playersHero().name(), font = UiTheme.fontBig, zoom = 0.8, color = UiTheme.flatTitle }));
    column.add(UiText({ text = characterLine(), color = UiTheme.flatDim }));
}

function characterLine() {
    local parts = [CharacterCard.guild, CharacterCard.calling].filter(@(i, part) part != "");
    return parts.len() > 0 ? parts.reduce(@(first, second) first + ", " + second) : "";
}
