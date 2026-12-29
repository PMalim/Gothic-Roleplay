// Step of the creator: the head and the face, both chosen from portraits (tools/ui-textures/heads.js).
LobbyHeadsInRow <- 6;
LobbyPortraitCalm <- [215, 212, 206, 255];
LobbyFacesOnPage <- 16;
LobbyFacesInRow <- 4;

class LobbyFaceStep {
    title = tr("Face");
    shot = "face";

    function build(panel, creator) {
        local draft = creator.draft;
        panel.add(UiText({ text = tr("Head shape and hair"), color = UiTheme.flatValue }));
        local heads = panel.add(UiGrid({ columns = LobbyHeadsInRow, gap = 6 }));
        foreach (head in LobbyLooks.heads[lobbySex(draft.look)]) {
            local model = head;
            heads.add(LobbyTile({
                file = playerPortrait(model, draft.look.face),
                active = draft.look.head == model,
                calm = LobbyPortraitCalm,
                onClick = function(tile) {
                    draft.look.head = model;
                    creator.refresh();
                },
            }));
        }

        local faces = lobbyTone(draft.look).faces;
        local pages = (faces.len() + LobbyFacesOnPage - 1) / LobbyFacesOnPage;
        local page = creator.facePage(faces, pages);
        panel.add(UiText({ text = tr("Face"), color = UiTheme.flatValue }));
        // One or two rows stay at the top instead of spreading over the whole height.
        local isShort = faces.len() <= 2 * LobbyFacesInRow;
        local grid = panel.add(UiGrid({ columns = LobbyFacesInRow, gap = 6, flex = isShort ? 0 : 1 }));

        for (local i = page * LobbyFacesOnPage; i < uiMin(faces.len(), (page + 1) * LobbyFacesOnPage); i++) {
            local face = faces[i];
            grid.add(LobbyTile({
                file = playerPortrait(draft.look.head, face),
                active = draft.look.face == face,
                calm = LobbyPortraitCalm,
                onClick = function(tile) {
                    draft.look.face = face;
                    creator.refresh();
                },
            }));
        }

        if (pages > 1) {
            arrows(panel, tr("Page ") + (page + 1) + " / " + pages, function(step) {
                creator.page = (page + step + pages) % pages;
                creator.refresh();
            });
        }
    }

    function arrows(panel, text, move) {
        local row = panel.add(UiRow({ gap = 8 }));
        row.add(UiFlatButton({ text = "<", w = 44, h = 32, onClick = @(button) move(-1) }));
        row.add(UiText({ text = text, flex = 1, align = "center", color = UiTheme.flatText }));
        row.add(UiFlatButton({ text = ">", w = 44, h = 32, onClick = @(button) move(1) }));
    }
}
