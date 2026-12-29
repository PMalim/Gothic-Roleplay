// Sounds of the scene.
class PrologueSounds {
    playing = null;

    constructor() {
        playing = [];
    }

    function play(file, volume = 1.0) {
        try {
            local sound = Sound(file);
            sound.volume = volume;
            sound.play();
            playing.append(sound);
        } catch (error) {
            print("Prologue: no sound " + file + ": " + error);
        }
    }

    function leave() {
        foreach (sound in playing) {
            sound.stop();
        }

        playing.clear();
    }
}
