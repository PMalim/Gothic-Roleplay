// What the server says about the texts above NPCs.
CSharpProtocol.on(NpcDebugModeMessage, function(message) {
    NpcbView.enabled = message.enabled;
    if (!message.enabled) {
        npcbViewClear();
    }
});

CSharpProtocol.on(NpcDebugMessage, function(message) {
    if (NpcbView.enabled) {
        NpcbView.infos[message.npc] <- { info = message, at = getTickCount() };
    }
});

CSharpProtocol.on(NpcSayMessage, function(message) {
    NpcbView.speech[message.npc] <- {
        text = message.text,
        until = getTickCount() + message.millis,
    };
});
