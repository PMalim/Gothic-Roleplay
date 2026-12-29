using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Items;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    private static readonly TimeSpan ShoutTime = TimeSpan.FromSeconds(4);

    private sealed partial class PlayerStory
    {
        /// <summary>
        /// A bonus from a conversation does not come from an item, so it has a sign on the screen instead of a model.
        /// </summary>
        private const string NoItem = "";

        public void Give(string item, int amount)
        {
            gamemode.GiveItem(player, item, amount);
            gamemode.Notify(player, Tr($"You get: {gamemode.TitleOf(item)} x{amount}"));
        }

        public void Take(string item, int amount)
        {
            int taken = Math.Min(amount, AmountOf(item));
            if (taken > 0 && gamemode.ledgers[player.Id].TryTake(item, taken))
            {
                player.Inventory.Remove(new ItemInstance(item), taken);
                gamemode.Notify(player, Tr($"You give: {gamemode.TitleOf(item)} x{taken}"));
            }
        }

        public void ChangeAffinity(string npc, int amount)
        {
            if (Find(npc) is { } found)
            {
                character.Relations.Reward(Director.IdentityOf(found), amount, 0, Director.Content.Settings);
            }
        }

        public void ChangeReputation(string community, int amount) =>
            gamemode.GainReputation(character, OrOwn(community), amount);

        public void Remember(string fact, int value)
        {
            character.Memory.Remember(fact, value, DateTimeOffset.UtcNow);
        }

        public void Forget(string fact)
        {
            character.Memory.Forget(fact);
        }

        public void ForgetDialogue(string dialogue) => DialogueMemory.Forget(character.Memory, dialogue, WhomFor(dialogue));

        public void StartMission(string mission) => gamemode.TryStart(player, character, mission, CanStart(mission));

        public void FinishMission(string mission) => gamemode.TryFinish(player, character, agent, mission);

        public void AbandonMission(string mission) => gamemode.Drop(player, character, mission);

        public void Apply(IReadOnlyList<ItemEffect> effects)
        {
            if (!gamemode.sheets.TryGetValue(player.Id, out PlayerSheet? sheet))
            {
                return;
            }

            var user = new PlayerItemUser(gamemode, player, sheet);
            foreach (ItemEffect effect in effects)
            {
                if (effect.Chance is not { } chance || Roll() < chance)
                {
                    effect.Apply(user, NoItem, Director.Content.Items);
                }
            }
        }

        public void Join(string guild)
        {
            Director.Guilds[character.Nickname] = guild;
            NoteGuild(character, guild);
            gamemode.Notify(player, Tr($"New guild: {Director.Content.Settings.Guilds[guild].Label}"));
        }

        public void Teleport(Position position, float angle)
        {
            gamemode.EndDialogue(player);
            player.Position = position;
            player.SetAngle(new Angle(angle), false);
        }

        public void OpenMarket(string market) => gamemode.OpenMarket(player, agent, market);

        public void Attack()
        {
            gamemode.EndDialogue(player);
            Director.Provoke(agent, player);
        }

        public void Notice(string text) => gamemode.Notify(player, text);

        public void Shout(string text) => Director.Say(agent, text, ShoutTime);

        public void AnimateNpc(string animation) => Animate(agent.Npc, animation);

        public void AnimatePlayer(string animation) => Animate(player, animation);

        private void Animate(Character? body, string animation)
        {
            try
            {
                body?.PlayAnimation(new AnimationName(animation));
            }
            catch (Exception error) when (error is GothicApiException or ArgumentException or ObjectDisposedException)
            {
                gamemode.server.Log($"Dialogue: the animation {animation} did not play: {error.Message}");
            }
        }
    }

    /// <summary>Runs the actions and saves the player.</summary>
    private void Run(Player player, PlayerStory story, string dialogue, StoryActions actions)
    {
        if (actions.IsEmpty)
        {
            return;
        }

        using var _ = causes.Begin("dialogue", dialogue);
        actions.Run(story);
        if (TryCharacter(player, out Players.PlayerCharacter? character))
        {
            SavePlayer(player, character);
        }
    }
}
