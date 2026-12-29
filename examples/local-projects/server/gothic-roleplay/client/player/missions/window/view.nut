// The journal.
class MissionView {
    list = null;
    details = null;
    chosen = "";

    constructor(window) {
        local card = window.add(UiCard({
            w = 680,
            padding = 22,
            gap = 10,
            scroll = "none",
            responsive = { small = { w = 600, padding = 16, gap = 6 } },
        }));

        card.add(UiText({ text = tr("Mission journal"), align = "center", color = UiTheme.flatTitle }));
        card.add(UiOrnament());

        local columns = card.add(UiRow({ gap = 20 }));
        list = columns.add(UiPanel({
            w = 230,
            h = 320,
            gap = 6,
            responsive = { small = { w = 200 } },
        }));
        details = MissionDetails(this, columns);

        card.add(UiOrnament());
        menuBackButton(card.add(UiRow()), window);
        refresh();
    }

    function refresh() {
        if (missionFind(chosen) == null) {
            chosen = Missions.list.len() > 0 ? Missions.list[0].id : "";
        }

        list.clear();
        addGroup(tr("In progress"), missionsOf(false));
        addGroup(tr("Finished"), missionsOf(true));
        details.show(missionFind(chosen));
    }

    function addGroup(title, missions) {
        if (missions.len() == 0) {
            return;
        }

        local view = this;
        list.add(UiText({ text = title, color = UiTheme.flatDim }));
        foreach (mission in missions) {
            list.add(UiFlatButton({
                text = mission.title,
                h = 32,
                active = mission.id == chosen,
                tag = mission.id,
                onClick = @(button) view.select(button.tag),
            }));
        }
    }

    function select(id) {
        chosen = id;
        foreach (button in list.children) {
            if (button instanceof UiFlatButton) {
                button.set({ active = button.tag == id });
            }
        }

        details.show(missionFind(id));
    }

    function askAbandon(mission) {
        local id = mission.id;
        Ui.confirm(
            tr("Abandon mission"),
            mission.title + tr(". The one who gave it will trust you a little less. Are you sure?"),
            @() CSharpProtocol.send(MissionAbandonMessage(id))
        );
    }
}
