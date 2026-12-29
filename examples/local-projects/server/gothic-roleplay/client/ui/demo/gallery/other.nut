// Page of the gallery: switches, bars, colours and buttons.
function uiGalleryMore(page) {
    page.add(UiCheckbox({ text = tr("Show hints"), checked = true }));
    page.add(UiSwitch({ text = tr("Fight mode"), checked = true }));
    local bar = UiProgress({ value = 40, text = "40 / 100" });

    page.add(uiField(tr("Life"), UiSlider({
        value = 40,
        onChange = function(slider, value) {
            bar.text = value.tointeger() + " / 100";
            bar.setValue(value);
        },
    })));

    page.add(uiField(tr("Bar"), bar));
    page.add(uiField(tr("Inventory"), UiKeyBind({ value = KEY_TAB, w = 180 })));
    local colors = page.add(UiGroup({ title = tr("Colour"), collapsible = true }));
    colors.add(UiColor({ value = [214, 160, 80] }));
    local buttons = page.add(UiRow({ wrap = true }));

    buttons.add(UiButton({
        text = "Menu",
        w = -1,
        icon = "O.TGA",
        onClick = function(button) {
            Ui.menu([tr("First"), tr("Second"), tr("Third")], @(i) Ui.toast("Menu: " + (i + 1)));
        },
    }));

    buttons.add(UiButton({
        text = tr("Question"),
        w = -1,
        onClick = function(button) {
            Ui.confirm(
                tr("Question"),
                tr("A modal window darkens the screen and blocks the windows below. Continue?"),
                @() Ui.toast(tr("Yes")),
                @() Ui.toast(tr("No"))
            );
        },
    }));

    buttons.add(UiButton({
        text = tr("Type"),
        w = -1,
        onClick = function(button) {
            Ui.prompt(tr("Name"), tr("Give a name:"), @(text) Ui.toast(tr("Typed: ") + text), {
                maxLength = 20,
            });
        },
    }));
}
