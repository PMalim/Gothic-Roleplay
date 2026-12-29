using GothicOnline.Api;
using GothicRoleplay.Dialogues.Memory;
using GothicRoleplay.Items;
using GothicRoleplay.Missions;
using GothicRoleplay.Players;
using GothicRoleplay.Rules;

namespace GothicRoleplay;

public sealed partial class Gamemode
{
    /// <summary>Requirements and actions on the live server: one player and the character they talk to.</summary>
    private sealed partial class PlayerStory(Gamemode gamemode, Player player, PlayerCharacter character, NpcAgent agent) : IStory
    {
        private AgentDirector Director => gamemode.director;
        private NpcIdentity Speaker => Director.IdentityOf(agent);

        public string Guild => Director.GuildOf(character.Nickname);
        public int Health => player.Health;
        public int MaxHealth => player.MaxHealth;
        public bool IsArmed => player.WeaponMode != WeaponMode.None;
        public double PlayHours => (character.PlaySeconds + (gamemode.server.Clock.Elapsed - character.CountedAt).TotalSeconds) / 3600;
        public int AmountOf(string item) => gamemode.AmountOf(player, item);
        public int ValueOf(PlayerAttribute attribute) => ReadAttribute(player, attribute);
        public bool Knows(string recipe) => character.Recipes.Contains(recipe);

        public bool HasBonus(string bonus) =>
            gamemode.sheets.TryGetValue(player.Id, out PlayerSheet? sheet)
            && sheet.Bonuses.Active.Any(active => active.Key.Equals(bonus, StringComparison.OrdinalIgnoreCase));

        public bool Wears(string item)
        {
            Equipment gear = player.Equipment;
            ItemInstance?[] worn = [gear.Armor, gear.MeleeWeapon, gear.RangedWeapon, gear.Helmet, gear.Shield, gear.Amulet, gear.Belt, gear.GetRing(Hand.Left), gear.GetRing(Hand.Right)];
            return worn.Any(one => one is { } known && known.Value.Equals(item, StringComparison.OrdinalIgnoreCase));
        }

        public Attitude Attitude => Director.AttitudeOf(agent, character.Nickname);
        public int ScoreOf(string npc) => Find(npc) is { } found ? Director.ScoreOf(found, character.Nickname) : 0;
        public int TalksWith(string npc) =>
            Find(npc) is { } found ? character.Relations.Npcs.FirstOrDefault(bond => bond.Key == found.Key)?.Talks ?? 0 : 0;
        public int AffinityOf(string npc) => Find(npc) is { } found ? character.Relations.AffinityOf(found.Key) : 0;
        public int ReputationIn(string community) => character.Relations.ReputationIn(community.Length > 0 ? community : Speaker.Community);
        public bool IsDead(string npc) => Find(npc) is { IsAlive: false };

        public bool IsLeader =>
            gamemode.LeaderOf(Speaker.Community) is not { } leader || leader == agent || !leader.IsAlive;

        public MissionState StateOf(string mission)
        {
            // One taken again is both: what counts is that it is under way.
            if (!character.Missions.IsActive(mission))
            {
                return character.Missions.IsDone(mission) ? MissionState.Done : MissionState.None;
            }

            if (gamemode.Book.Find(mission) is not { } definition)
            {
                return MissionState.None;
            }

            return MissionGoals.AreMet(mission, definition, this) ? MissionState.Ready : MissionState.Active;
        }

        public bool CanStart(string mission) => gamemode.Book.CanTake(mission, character.Missions, this);
        public int TimesSaid(string dialogue) => DialogueMemory.TimesSaid(character.Memory, dialogue, WhomFor(dialogue));

        public int Recall(string fact) => character.Memory.Recall(fact);
        public TimeSpan? TimeSince(string fact) => DateTimeOffset.UtcNow - character.Memory.ChangedAt(fact);

        public int Minute => gamemode.server.Time.Hour * 60 + gamemode.server.Time.Minute;
        public string Activity => agent.Activity ?? "";
        public double Roll() => Random.Shared.NextDouble();

        /// <summary>
        /// A dialogue of one character is held only with it; a shared one counts separately with everybody, so with the
        /// present one.
        /// </summary>
        private string WhomFor(string dialogue) =>
            Director.Content.Dialogues.OwnersOf(dialogue) is { Count: > 0 } owners && !owners.Any(Director.Content.IsGroup) ? "" : agent.Key;

        private NpcAgent? Find(string npc) =>
            npc.Length == 0 ? agent : Director.Agents.FirstOrDefault(other => NpcKey.Matches(other.Key, npc));
    }

    private PlayerStory? StoryOf(Player player, NpcAgent agent) =>
        TryCharacter(player, out PlayerCharacter? character) ? new PlayerStory(this, player, character, agent) : null;
}
