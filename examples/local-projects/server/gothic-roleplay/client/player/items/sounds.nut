// Sounds of used items.
ItemSoundLimit <- 8;
ItemSounds <- { playing = [] };

function itemSoundPlay(id, file) {
    if (!isPlayerCreated(id)) {
        return;
    }

    ItemSounds.playing = ItemSounds.playing.filter(@(i, sound) sound.isPlaying());
    if (ItemSounds.playing.len() >= ItemSoundLimit) {
        ItemSounds.playing.remove(0).stop();
    }

    local sound = Sound3d(file);
    sound.setTargetPlayer(id);
    sound.play();
    ItemSounds.playing.append(sound);
}

CSharpProtocol.on(SoundMessage, function(message) {
    itemSoundPlay(message.player, message.sound);
});
