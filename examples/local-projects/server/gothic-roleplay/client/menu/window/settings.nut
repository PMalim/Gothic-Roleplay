// Settings of the interface, the chat and the game.
MenuScales <- [0.75, 1.0, 1.25, 1.5];

class MenuSettingsView {
    window = null;
    sliders = null;
    scaleButtons = null;
    shownSwitch = null;

    constructor(owner) {
        window = owner.weakref();
        sliders = {};
        scaleButtons = [];

        local card = menuCard(owner, tr("Settings"), 520);
        card.set({ gap = 5, padding = 18 });
        buildChat(card);
        buildInterface(card);
        buildGame(card);
        card.add(UiOrnament());

        local view = this;
        local actions = card.add(UiRow({ gap = 6 }));
        actions.add(UiFlatButton({
            text = tr("Reset chat"),
            h = 30,
            flex = 1,
            onClick = @(button) view.resetChat(),
        }));
        menuBackButton(actions, owner);
    }

    function heading(parent, text) {
        parent.add(UiText({ text = text, color = UiTheme.flatValue }));
    }

    function buildChat(parent) {
        heading(parent, tr("Chat"));
        chatSlider(parent, "width", tr("Width"));
        chatSlider(parent, "rows", tr("Number of lines"), "");
        chatSlider(parent, "text", tr("Text size"));
        chatSlider(parent, "back", tr("Background"));

        shownSwitch = parent.add(UiSwitch({
            text = tr("Show chat (F7)"),
            checked = chatIsShown(),
            onChange = @(control, on) chatShow(on),
        }));
    }

    function chatSlider(parent, name, caption, unit = "%") {
        local limit = ChatLimits[name];
        sliders[name] <- slider(
            parent,
            caption,
            { min = limit.low, max = limit.high, step = limit.step, value = chatSettings()[name] },
            unit,
            @(value) chatSettingsSet(name, value)
        );
    }

    function gameSlider(parent, name, caption) {
        local setting = GameSettings[name];
        sliders[name] <- slider(
            parent,
            caption,
            { min = setting.low, max = setting.high, step = 5, value = gameSetting(name) },
            "%",
            @(value) gameSettingSet(name, value)
        );
    }

    function slider(parent, caption, range, unit, apply) {
        range.textFor <- @(value) value.tointeger() + unit;
        range.onChange <- @(control, value) apply(value);
        range.flex <- 1;

        local control = UiSlider(range);
        parent.add(uiField(caption, control, 170, 0));
        return control;
    }

    function buildInterface(parent) {
        local view = this;
        heading(parent, tr("Interface scale"));
        local row = parent.add(UiRow({ gap = 6 }));

        foreach (scale in MenuScales) {
            scaleButtons.append(row.add(UiFlatButton({
                text = (scale * 100).tointeger() + "%",
                h = 28,
                flex = 1,
                tag = scale,
                onClick = @(button) view.useScale(button.tag),
            })));
        }

        gameSlider(parent, "names", tr("Character names"));
        showScale();
    }

    function buildGame(parent) {
        heading(parent, tr("Game"));
        gameSlider(parent, "sound", tr("Volume"));
        gameSlider(parent, "sight", tr("View distance"));
    }

    function useScale(scale) {
        Ui.setUserScale(scale);
        showScale();
    }

    function showScale() {
        foreach (button in scaleButtons) {
            button.set({ active = fabs(button.tag - Ui.userScale) < 0.01 });
        }
    }

    function resetChat() {
        chatSettingsReset();
        foreach (name, value in chatSettings()) {
            sliders[name].setValue(value);
        }
    }
}

Ui.view("menu.settings", function(data) {
    local window = menuWindow();
    window.tag = MenuSettingsView(window);
    return window;
});
