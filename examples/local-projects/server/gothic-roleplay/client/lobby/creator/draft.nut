// The character being created, before it is sent.
class LobbyDraft {
    key = "";
    name = "";
    look = null;

    constructor(character) {
        look = lobbyRandomLook(false);
        if (character != null) {
            key = character.key;
            name = character.name;
        }
    }

    function chooseSex(female) {
        if (look.female != female) {
            local fresh = lobbyRandomLook(female);
            fresh.height = look.height;
            fresh.build = look.build;
            look = fresh;
        }
    }

    function chooseSkin(skin) {
        if (look.skin != skin) {
            look.skin = skin;
            look.face = lobbyTone(look).faces[0];
        }
    }

    function shuffle() {
        look = lobbyRandomLook(look.female);
    }
}
