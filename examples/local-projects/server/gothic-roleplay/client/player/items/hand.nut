// The item held in the hand while it is used.
ItemHandSlots <- ["", "ZS_LEFTHAND", "ZS_RIGHTHAND"];

ItemHand <- {
    instance = "",
    slot = "",
    item = null,
};

function itemHandNpc() {
    local pointer = getPlayerPtr(heroId);
    return pointer != null ? Npc(pointer) : null;
}

function itemInUse(instance) {
    return ItemHand.instance != "" && ItemHand.instance == instance.toupper();
}

function itemHandHide() {
    local slot = ItemHand.slot;
    ItemHand.instance = "";
    ItemHand.slot = "";
    ItemHand.item = null;

    if (slot == "") {
        return;
    }

    local npc = itemHandNpc();
    if (npc != null) {
        npc.removeFromSlot(slot, false, true);
    }
}

function itemHandShow(instance, hand) {
    itemHandHide();
    ItemHand.instance = instance;

    local slot = ItemHandSlots[hand];
    local npc = slot != "" ? itemHandNpc() : null;
    if (npc == null) {
        return;
    }

    ItemHand.item = Item(instance);
    ItemHand.slot = slot;
    npc.putInSlot(slot, ItemHand.item, false);
}

CSharpProtocol.on(ItemUseStateMessage, function(message) {
    if (message.player != heroId) {
        return;
    }

    if (message.item == "") {
        ItemWork.lasting = false;
        itemHandHide();
    } else {
        itemHandShow(message.item, message.hand);
        itemWorkStarted(message.lasting);
    }
});
