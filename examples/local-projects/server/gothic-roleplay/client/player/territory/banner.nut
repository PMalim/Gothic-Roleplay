// The big name of a place on the screen.
TerritoryBannerTop <- 0.27;
TerritoryBannerNameZoom <- 1.9;
TerritoryBannerSmallZoom <- 1.25;
TerritoryBannerHintZoom <- 1.0;
TerritoryBannerRule <- 210;
TerritoryBannerDiamond <- 12;
TerritoryBannerRise <- 14;

class TerritoryBanner {
    parts = null;
    halo = null;
    leftRule = null;
    rightRule = null;
    diamond = null;

    constructor() {
        halo = UiBox(UiTheme.texHalo);
        leftRule = UiBox(UiTheme.texFill);
        rightRule = UiBox(UiTheme.texFill);
        diamond = UiBox(UiTheme.texDiamond);
        parts = [];
        foreach (font in [UiTheme.fontBig, UiTheme.font, UiTheme.font]) {
            parts.append({ font = font, shadow = UiGlyphs(font), light = UiGlyphs(font) });
        }
    }

    function draw(place, strength) {
        local centre = Ui.width / 2;
        local nameZoom = nameZoomFor(place.name);
        local y = (Ui.height * TerritoryBannerTop).tointeger() + uiPx(TerritoryBannerRise * (1.0 - strength));
        drawHalo(centre, y, place.color, strength);
        line(parts[0], place.name, centre, y, UiTheme.flatLit, nameZoom, strength);

        y += uiPx(46 * nameZoom);
        drawRule(centre, y, place.color, strength);

        y += uiPx(14);
        line(parts[1], place.relation, centre, y, place.color, TerritoryBannerSmallZoom, strength);

        y += uiPx(UiTheme.lineHeight * TerritoryBannerSmallZoom + 6);
        line(parts[2], place.hint, centre, y, UiTheme.flatText, TerritoryBannerHintZoom, strength);
    }

    function nameZoomFor(name) {
        local width = uiTextWidth(name, UiTheme.fontBig, TerritoryBannerNameZoom);
        local room = Ui.width * 0.86;
        return width > room ? TerritoryBannerNameZoom * room / width : TerritoryBannerNameZoom;
    }

    function line(part, text, centre, y, color, zoom, strength) {
        local x = centre - uiTextWidth(text, part.font, zoom) / 2;
        local step = uiMax(1, uiPx(1.6 * zoom));
        part.shadow.draw(x + step, y + step, text, faded(UiTheme.textShadow, strength * strength), zoom);
        part.light.draw(x, y, text, faded(color, strength), zoom);
    }

    function drawHalo(centre, y, color, strength) {
        local width = uiPx(760);
        local height = uiPx(230);
        halo.draw(centre - width / 2, y - uiPx(62), width, height, faded([color[0], color[1], color[2], 38], strength));
    }

    function drawRule(centre, y, color, strength) {
        local length = (uiPx(TerritoryBannerRule) * strength).tointeger();
        local size = uiPx(TerritoryBannerDiamond);
        local gap = size;
        local thickness = uiMax(1, uiPx(1));
        local dim = faded([color[0], color[1], color[2], 150], strength);
        leftRule.draw(centre - gap - length, y, length, thickness, dim);
        rightRule.draw(centre + gap, y, length, thickness, dim);
        diamond.draw(centre - size / 2, y - size / 2, size, size, faded(color, strength));
    }

    function faded(color, strength) {
        return [color[0], color[1], color[2], (color[3] * strength).tointeger()];
    }

    function hide() {
        foreach (box in [halo, leftRule, rightRule, diamond]) {
            box.hide();
        }

        foreach (part in parts) {
            part.shadow.hide();
            part.light.hide();
        }
    }

    function shown() {
        return parts[0].light.shown;
    }
}
