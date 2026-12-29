namespace GothicRoleplay.Items;

/// <summary>The character effects work on. In the game a player, in tests a stand-in.</summary>
public interface IItemUser
{
    int MaxHealth { get; }
    int MaxMana { get; }
    int MaxStamina { get; }
    /// <summary>Changes health. Poison does not kill: at least 1 point stays.</summary>
    void ChangeHealth(int amount);
    void ChangeMana(int amount);
    void ChangeStamina(int amount);
    void Raise(PlayerAttribute attribute, int amount);
    void AddBonus(string key, BonusDefinition bonus, string item, double seconds);
    /// <summary>Ends the bonus with this key; null: all harmful ones.</summary>
    void EndBonus(string? key);
    void Give(string item, int amount);
    void Learn(IReadOnlyList<string> recipes);
    void Notice(string text);
    void ShowVisual(string effect, double seconds);
    void PlaySound(string sound);
}
