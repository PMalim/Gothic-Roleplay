// The conversation after the scene: greeting, two questions with answers, farewell. Then the answers go to the server.
class PrologueTalk {
    words = null;
    lines = null;
    until = 0;
    home = -1;
    calling = -1;
    asking = "";
    isDone = false;
    isSent = false;

    constructor(message) {
        words = message;
        lines = [];
        foreach (line in message.greeting) {
            captain(line);
        }

        captain(message.askHome, "home");
    }

    function captain(text, question = "") {
        if (text != "") {
            lines.append({ isHero = false, text = text, question = question });
        }
    }

    function hero(text) {
        lines.append({ isHero = true, text = text, question = "" });
    }

    function update(now) {
        if (asking != "" || isDone || now < until) {
            return;
        }

        next(now);
    }

    function next(now) {
        if (lines.len() == 0) {
            isDone = true;
            prologueScreen().say("", "");
            return;
        }

        local line = lines[0];
        lines.remove(0);
        prologueScreen().say(line.isHero ? getPlayerName(heroId) : words.captain, line.text);
        prologueSpeaks(line.isHero);

        if (line.question != "") {
            ask(line.question);
            return;
        }

        until = now + 1400 + line.text.len() * 50;
    }

    function ask(question) {
        asking = question;
        prologuePointer(true);
        if (question == "home") {
            prologueScreen().ask(words.homeAnswers, words.homeNotes);
        } else {
            prologueScreen().ask(words.callingAnswers, words.callingNotes);
        }
    }

    // A line can be hurried, a question cannot.
    function hurry() {
        if (asking == "" && !isDone) {
            until = 0;
        }
    }

    function answer(index) {
        if (asking == "") {
            return;
        }

        local question = asking;
        asking = "";
        until = 0;
        prologuePointer(false);
        prologueScreen().answered();
        if (question == "home") {
            home = index;
            hero(words.homeAnswers[index]);
            captain(words.homeReplies[index]);
            captain(words.askCalling, "calling");
            return;
        }

        calling = index;
        hero(words.callingAnswers[index]);
        captain(words.callingReplies[index]);
        foreach (line in words.farewell) {
            captain(line);
        }
    }

    function send() {
        if (!isSent) {
            isSent = true;
            CSharpProtocol.send(PrologueDoneMessage(home, calling));
        }
    }
}
