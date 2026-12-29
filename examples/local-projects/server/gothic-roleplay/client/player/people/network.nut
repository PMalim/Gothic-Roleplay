// Identities of players and saving the notes on the server.
CSharpProtocol.on(PlayerIdentityMessage, function(message) {
    if (!playersIs(message.player)) {
        return;
    }

    local person = playersEnsure(message.player);
    person.key = message.key;
    person.head = message.head;
    person.face = message.face;
    person.showName();
});

function playerMemorySend(key) {
    local record = playerMemoryOf(key);
    CSharpProtocol.send(PersonMemoryMessage(key, record.name, record.relation, record.note));
}

CSharpProtocol.on(PersonMemoryMessage, function(message) {
    if (message.name == "" && message.note == "" && playerRelationIsStranger(message.relation)) {
        if (!playerMemoryIsEmpty(message.key)) {
            playerMemorySend(message.key);
        }

        return;
    }

    playerMemorySave(message.key, message.name, message.relation, message.note);
    local person = playersByKey(message.key);
    if (person != null) {
        person.showName();
    }
});
