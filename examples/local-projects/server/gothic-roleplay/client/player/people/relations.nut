// Relations the player can choose for others.
PlayerRelations <- [
    { id = "stranger", title = tr("Stranger"), color = [255, 255, 255] },
    { id = "acquaintance", title = tr("Acquaintance"), color = [240, 220, 160] },
    { id = "friend", title = tr("Friend"), color = [130, 220, 130] },
    { id = "family", title = tr("Family"), color = [130, 190, 255] },
    { id = "rival", title = tr("Rival"), color = [255, 170, 80] },
    { id = "enemy", title = tr("Enemy"), color = [255, 90, 80] },
];

function playerRelation(id) {
    foreach (relation in PlayerRelations) {
        if (relation.id == id) {
            return relation;
        }
    }

    return PlayerRelations[0];
}

function playerRelationIsStranger(id) {
    return playerRelation(id).id == PlayerRelations[0].id;
}
