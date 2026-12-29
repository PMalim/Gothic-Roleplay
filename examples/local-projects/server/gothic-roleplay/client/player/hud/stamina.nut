// Stamina as the server counts it.
PlayerStamina <- {
    value = 0,
    max = 0,
};

CSharpProtocol.on(StaminaMessage, function(message) {
    PlayerStamina.value = message.value;
    PlayerStamina.max = message.maximum;
});
