// Panels with ready options: a row, and a panel that always scrolls.
class UiRow extends UiPanel {
    constructor(options = null) {
        row = true;
        base.constructor(options);
    }
}

class UiScroll extends UiPanel {
    constructor(options = null) {
        scroll = "always";
        flex = 1;
        base.constructor(options);
    }

    function prefH(width) {
        return uiPx(160);
    }

    function leastH(width) {
        return uiPx(90);
    }
}
