// Naming another player: name, relation and note.
class PlayerPersonView {
    window = null;
    person = null;
    relation = "";
    nameInput = null;
    noteInput = null;
    relationButtons = null;
    forgetButton = null;

    constructor(owner, shown) {
        window = owner.weakref();
        person = shown;
        relation = person.relation().id;
        relationButtons = [];

        local card = owner.add(UiCard({ w = 380, padding = 22, gap = 10, scroll = "none" }));
        card.add(UiText({
            text = person.name(),
            align = "center",
            color = UiTheme.flatTitle,
        }));

        card.add(UiOrnament());
        buildName(card);
        buildRelations(card);
        buildNote(card);
        card.add(UiOrnament());
        buildActions(card);
        showRelation();
    }

    function buildName(parent) {
        local view = this;
        parent.add(UiText({ text = tr("Name"), color = UiTheme.flatText }));

        nameInput = parent.add(UiInput({
            flat = true,
            text = person.memory().name,
            maxLength = PlayerMemory.nameLength,
            placeholder = tr("What will you call them?"),
            onSubmit = @(input, text) view.save(),
        }));
    }

    function buildRelations(parent) {
        local view = this;
        parent.add(UiText({ text = tr("Relation"), color = UiTheme.flatText }));
        local row = null;

        foreach (i, item in PlayerRelations) {
            if (i % 3 == 0) {
                row = parent.add(UiRow({ gap = 6 }));
            }

            relationButtons.append(row.add(UiFlatButton({
                text = item.title,
                h = 28,
                flex = 1,
                tag = item.id,
                onClick = @(button) view.choose(button.tag),
            })));
        }
    }

    function buildNote(parent) {
        local view = this;
        parent.add(UiText({ text = tr("Note"), color = UiTheme.flatText }));

        noteInput = parent.add(UiInput({
            flat = true,
            text = person.note(),
            maxLength = PlayerMemory.noteLength,
            placeholder = tr("Only for you"),
            onSubmit = @(input, text) view.save(),
        }));
    }

    function buildActions(parent) {
        local view = this;
        local row = parent.add(UiRow({ gap = 6 }));

        row.add(UiFlatButton({
            text = tr("Save"),
            h = 30,
            flex = 1,
            onClick = @(button) view.save(),
        }));

        forgetButton = row.add(UiFlatButton({
            text = tr("Forget"),
            h = 30,
            flex = 1,
            onClick = @(button) view.forget(),
        }));

        row.add(UiFlatButton({
            text = tr("Cancel"),
            h = 30,
            flex = 1,
            onClick = @(button) view.window.close(),
        }));
    }

    function start() {
        Ui.flush();
        Ui.setFocus(nameInput);
    }

    function choose(id) {
        relation = id;
        showRelation();
    }

    function showRelation() {
        foreach (button in relationButtons) {
            button.set({ active = button.tag == relation });
        }
    }

    function save() {
        person.remember(nameInput.text, relation, noteInput.text);
        window.close();
    }

    function forget() {
        person.forget();
        window.close();
    }
}
