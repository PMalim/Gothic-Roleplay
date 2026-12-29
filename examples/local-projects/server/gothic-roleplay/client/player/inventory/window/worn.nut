// What the hero wears, around an open frame in which the hero stands.
PlayerWornPlaces <- [
    { side = 0, title = tr("Melee weapon"), sign = UiTheme.texSword, read = @() getPlayerMeleeWeapon(heroId) },
    { side = 0, title = tr("Ranged weapon"), sign = UiTheme.texBow, read = @() getPlayerRangedWeapon(heroId) },
    { side = 0, title = tr("Armor"), sign = UiTheme.texShield, read = @() getPlayerArmor(heroId) },
    { side = 0, title = tr("Belt"), sign = UiTheme.texBag, read = @() getPlayerBelt(heroId) },
    { side = 1, title = tr("Amulet"), sign = UiTheme.texDiamond, read = @() getPlayerAmulet(heroId) },
    { side = 1, title = tr("Ring"), sign = UiTheme.texDiamondLine, read = @() getPlayerRing(heroId, HAND_LEFT) },
    { side = 1, title = tr("Ring"), sign = UiTheme.texDiamondLine, read = @() getPlayerRing(heroId, HAND_RIGHT) },
    { side = 1, title = tr("Rune or scroll"), sign = UiTheme.texMeteor, read = @() getPlayerSpell(heroId, 0) },
];

// A place for something worn. An empty one shows what belongs there.
class PlayerWornTile extends UiFlatItem {
    sign = "";
    picture = null;

    function build() {
        base.build();
        picture = box(sign);
    }

    function paint() {
        base.paint();
        if (instance != "") {
            picture.hide();
            return;
        }

        local size = rw * 45 / 100;
        picture.draw(rx + (rw - size) / 2, ry + (rh - size) / 2, size, size, UiTheme.flatOff);
    }
}

// The open middle of the frame: the hero is seen through it. Dragging walks the camera around.
class PlayerWornFigure extends UiElement {
    _from = 0;

    constructor(options = null) {
        interactive = true;
        base.constructor(options);
    }

    function pressed(px, py) {
        _from = px;
    }

    function dragged(px, py) {
        playerWornCameraTurn((px - _from) * 360.0 / uiMax(1, 2 * rw));
        _from = px;
    }
}

// The frame has no ground while the camera shows the hero in it, and an even one otherwise.
class PlayerWornFrame extends UiCard {
    open = false;

    function paint() {
        if (open) {
            fill.hide();
        } else {
            fill.draw(rx, ry, rw, rh, UiTheme.flatPanel);
        }

        border.draw(rx, ry, rw, rh);
    }
}

class PlayerInventoryWorn {
    view = null;
    frame = null;
    figure = null;
    tiles = null;

    constructor(owner, parent) {
        view = owner.weakref();
        tiles = [];
        frame = parent.add(PlayerWornFrame({
            w = 350,
            h = 584,
            row = true,
            padding = 16,
            gap = 8,
            scroll = "none",
            responsive = {
                medium = { w = 290, h = 520 },
                small = { visible = false },
            },
        }));

        addSide(0);
        figure = frame.add(PlayerWornFigure({ flex = 1, h = "100%" }));
        addSide(1);
        playerWornCameraStart(figure);
        follow();
    }

    function follow() {
        if (frame.open != PlayerWornCamera.on) {
            frame.set({ open = PlayerWornCamera.on });
        }
    }

    function addSide(side) {
        local part = this;
        local column = frame.add(UiPanel({
            w = 62,
            gap = 10,
            scroll = "none",
            responsive = { medium = { w = 54 } },
        }));

        foreach (place in PlayerWornPlaces) {
            if (place.side == side) {
                tiles.append({
                    place = place,
                    tile = column.add(PlayerWornTile(playerBox(62, 54, 46, {
                        sign = place.sign,
                        solid = true,
                        onClick = @(tile) part.view.revealInstance(tile.instance),
                    }))),
                });
            }
        }
    }

    function show() {
        foreach (worn in tiles) {
            local item = worn.place.read();
            worn.tile.set({
                instance = item != null ? item.instance : "",
                tooltip = item != null ? playerItemTitle(item) : worn.place.title,
            });
        }
    }
}
