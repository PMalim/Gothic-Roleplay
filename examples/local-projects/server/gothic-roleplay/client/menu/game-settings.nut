// Settings of Gothic that the menu can change.
GameSettings <- {
    names = {
        low = 60,
        high = 200,
        read = @() Focus.size * 100,
        apply = @(percent) Focus.size = percent / 100.0,
    },
    sound = {
        low = 0,
        high = 100,
        read = @() getSoundVolume() * 100,
        apply = @(percent) setSoundVolume(percent / 100.0),
    },
    sight = {
        low = 20,
        high = 300,
        read = @() getSightFactor() * 100,
        apply = @(percent) setSightFactor(percent / 100.0),
    },
};

function gameSetting(name) {
    local setting = GameSettings[name];
    return uiClamp((setting.read() + 0.5).tointeger(), setting.low, setting.high);
}

function gameSettingSet(name, percent) {
    local setting = GameSettings[name];
    local value = uiClamp(percent.tointeger(), setting.low, setting.high);
    setting.apply(value);
    uiStore("game." + name, value);
}

addEventHandler("onInit", function() {
    foreach (name, setting in GameSettings) {
        local saved = uiStored("game." + name);
        if (typeof saved == "integer" || typeof saved == "float") {
            setting.apply(uiClamp(saved.tointeger(), setting.low, setting.high));
        }
    }
});
