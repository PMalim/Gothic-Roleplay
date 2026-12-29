// Page of the gallery: fields of a form.
function uiGalleryForm(page) {
    page.add(uiField(tr("First name"), UiInput({
        placeholder = tr("type a first name"),
        maxLength = 24,
        tooltip = tr("Ctrl+A, C, X, V; Shift selects"),
    })));

    page.add(uiField(tr("Password"), UiInput({ password = true, maxLength = 32 })));
    page.add(uiField(tr("Age"), UiNumber({ value = 30, min = 1, max = 120, w = 110 })));

    page.add(uiField(tr("Guild"), UiDropdown({
        items = [
            { text = tr("Mercenaries"), value = "SLD" },
            { text = tr("City guard"), value = "MIL" },
            { text = tr("Paladins"), value = "PAL" },
            { text = tr("Fire mages"), value = "KDF" },
            { text = tr("Dragon hunters"), value = "DJG" },
            { text = tr("Hunters"), value = "HUN" },
        ],
        placeholder = tr("choose..."),
        onChange = function(dropdown, index) {
            Ui.toast(tr("Guild: ") + dropdown.textAt(index) + " (" + dropdown.value() + ")");
        },
    })));

    page.add(uiField(tr("City"), UiCombo({
        items = ["Khorinis", "Onar", tr("Lobart's farm"), tr("Monastery"), tr("Bandit camp")],
        placeholder = tr("type or choose"),
    })));

    page.add(uiField(tr("Skills"), UiMultiDropdown({
        items = [tr("Sword"), tr("Bow"), tr("Magic"), tr("Sneaking"), tr("Alchemy")],
        chosen = [0, 2],
    })));

    page.add(uiField(tr("Level"), UiRadio({
        items = [tr("easy"), tr("normal"), tr("hard")],
        selected = 1,
    })));

    page.add(uiField(tr("Description"), UiTextArea({ rows = 3, placeholder = tr("a few sentences about the character") })));
}
