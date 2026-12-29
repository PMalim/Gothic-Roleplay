using GothicRoleplay.Items;

namespace GothicRoleplay.Rules;

/// <summary>What actions of dialogues and missions can change.</summary>
public interface IStory : IStoryView
{
    void Give(string item, int amount);
    void Take(string item, int amount);
    void ChangeAffinity(string npc, int amount);
    void ChangeReputation(string community, int amount);
    void Remember(string fact, int value);
    void Forget(string fact);
    void ForgetDialogue(string dialogue);
    void StartMission(string mission);
    void FinishMission(string mission);
    void AbandonMission(string mission);
    void Apply(IReadOnlyList<ItemEffect> effects);
    void Join(string guild);
    void Teleport(Position position, float angle);
    void OpenMarket(string market);
    /// <summary>The speaker and their group attack the player.</summary>
    void Attack();
    void Notice(string text);
    /// <summary>A line above the head of the speaker.</summary>
    void Shout(string text);
    void AnimateNpc(string animation);
    void AnimatePlayer(string animation);

    void Earn(int experience);
    void ChangePoints(int amount);
    /// <summary>The community of the speaker pays for the work done.</summary>
    void PayWage();
    /// <summary>Pays for the killed beasts of this visit.</summary>
    void PayBounty(string visit);
    /// <summary>The player pays the whole fine in the community of the speaker.</summary>
    void PayFine();
    void Imprison();
    void Cure();
    void Rent(string room);
    void GiveHorse(string npc);
    /// <summary>The player starts this round of a guard.</summary>
    void StartPatrol(string patrol);
    /// <summary>Tries to steal from the pocket of the speaker.</summary>
    void PickPocket();
}
