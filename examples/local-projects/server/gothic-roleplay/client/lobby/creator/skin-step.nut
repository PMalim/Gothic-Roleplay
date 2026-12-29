// Step of the creator: sex and skin.
LobbySkinPatch <- [0.12, 0.56, 0.20, 0.14];

class LobbySkinStep {
    title = tr("Skin");
    shot = "body";

    function build(panel, creator) {
        local draft = creator.draft;
        panel.add(UiText({ text = tr("Complexion"), color = UiTheme.flatValue }));
        local grid = panel.add(UiGrid({ columns = 4, gap = 10 }));

        foreach (tone in LobbyLooks.tones[lobbySex(draft.look)]) {
            local skin = tone.skin;
            grid.add(LobbyTile({
                file = lobbySkinTexture(skin),
                uv = LobbySkinPatch,
                caption = tone.name,
                h = 100,
                active = draft.look.skin == skin,
                onClick = function(tile) {
                    draft.chooseSkin(skin);
                    creator.refresh();
                },
            }));
        }

        panel.add(UiText({
            text = tr("Faces in the next step match the chosen complexion."),
            wrap = true,
            color = UiTheme.flatDim,
        }));
    }
}
