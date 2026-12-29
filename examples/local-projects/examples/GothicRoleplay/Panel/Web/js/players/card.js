// The sheet of a player: everything about a character and everything one can change in it. Somebody on the server is
// opened by the number, a known character by the key; from then on both work the same.
import { get } from "../api.js";
import { fill, h, tabs } from "../dom.js";
import { loadCatalog } from "../npc/catalog.js";
import { characterTab } from "./character.js";
import { diaryTab } from "./diary.js";
import { header } from "./header.js";
import { itemsTab } from "./items.js";
import { knowledgeTab } from "./knowledge.js";
import { relationsTab } from "./relations.js";
import { changing, nothing } from "./sheet.js";

const TABS = [["character", tr("Character")], ["items", tr("Items")], ["relations", tr("Relations")], ["knowledge", tr("Missions and knowledge")], ["diary", tr("Diary")]];

/** who: { id } or { key }. */
export function openCard(page, who) {
    let isOpen = true;
    let tab = "character";
    let item = "";
    let shown = null;
    fill(page, nothing(tr("Loading...")));
    load();
    return () => { isOpen = false; };

    async function load() {
        try {
            const [sheet, catalog] = await Promise.all([get("player", who), loadCatalog()]);
            if (!isOpen) return;
            shown = { ...sheet, catalog };
            draw();
        } catch (error) {
            if (isOpen) fill(page, h("p", {}, error.message), h("a", { href: "#/players" }, tr("Back to the list")));
        }
    }

    function choose(next, only = "") {
        tab = next;
        item = only;
        draw();
    }

    function draw() {
        const { player } = shown;
        // A change redraws the sheet, and the reader must not lose the place.
        const view = page.parentElement;
        const top = view?.scrollTop ?? 0;
        const change = changing(player.key ? { key: player.key } : { id: player.id }, load);
        fill(page, header(player, change, load), player.isChoosing
            ? nothing(tr("This player is still choosing a character."))
            : [
                !player.isLoaded && h("p", { class: "error" }, tr("The database has not loaded this character, so it cannot be changed yet.")),
                !player.isOnline && nothing(tr("The player is away. Changes will wait for the next entry to the game.")),
                tabs(TABS, tab, next => choose(next)),
                body(change),
            ]);
        if (view) view.scrollTop = top;
    }

    function body(change) {
        const { player, catalog, origins } = shown;
        switch (tab) {
            case "items": return itemsTab(player, origins, change, only => choose("diary", only));
            case "relations": return relationsTab(player, change);
            case "knowledge": return knowledgeTab(player, change);
            case "diary": return diaryTab(player, item, () => choose("diary"));
            default: return characterTab(player, catalog, change);
        }
    }
}
