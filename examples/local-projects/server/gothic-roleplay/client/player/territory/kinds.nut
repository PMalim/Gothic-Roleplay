// Kinds of territories and their colours.
TerritoryKinds <- {
    city = tr("City"),
    farm = tr("Farm"),
    tavern = tr("Tavern"),
    monastery = tr("Monastery"),
    camp = tr("Camp"),
    guild = tr("Guild"),
    travellers = tr("Travellers"),
};

function territoryKind(id) {
    return id in TerritoryKinds ? TerritoryKinds[id] : id;
}
