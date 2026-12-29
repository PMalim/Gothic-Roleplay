// What the server told about the everyday life of the own character.
PlayerLife <- {
    level = 0,
    experience = 0,
    from = 0,
    to = 1,
    points = 0,
    food = 0,
    isWellFed = false,
    isHungry = false,
    wound = 0,
    fever = 0,
    fine = 0,
    wage = 0,
    horse = "",
    company = "",
    isChilled = false,
    isTired = false,
    faith = "",
    isOnDuty = false,
};

CSharpProtocol.on(LifeMessage, function(message) {
    PlayerLife.level = message.level;
    PlayerLife.experience = message.experience;
    PlayerLife.from = message.experienceFrom;
    PlayerLife.to = message.experienceTo;
    PlayerLife.points = message.points;
    PlayerLife.food = message.food;
    PlayerLife.isWellFed = message.isWellFed;
    PlayerLife.isHungry = message.isHungry;
    PlayerLife.wound = message.wound;
    PlayerLife.fever = message.fever;
    PlayerLife.fine = message.fine;
    PlayerLife.wage = message.wage;
    PlayerLife.horse = message.horse;
    PlayerLife.company = message.company;
    PlayerLife.isChilled = message.isChilled;
    PlayerLife.isTired = message.isTired;
    PlayerLife.faith = message.faith;
    PlayerLife.isOnDuty = message.isOnDuty;
});

function lifeFoodState() {
    if (PlayerLife.isWellFed) {
        return tr("Well fed: stamina returns faster");
    }

    return PlayerLife.isHungry
        ? tr("Hungry: stamina returns more slowly")
        : tr("Neither full nor hungry");
}
