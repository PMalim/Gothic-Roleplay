using GothicOnline;
using GothicRoleplay.Agents;
using GothicRoleplay.Items;
using GothicRoleplay.Rules;

/// <summary>Player state set by hand; actions change it and are written down in Calls.</summary>
sealed class FakeStory : IStory
{
    public Dictionary<string, int> Bag { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Facts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, TimeSpan> Ages { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MissionState> States { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Affinities { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Reputations { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<PlayerAttribute, int> Stats { get; } = [];
    public HashSet<string> Worn { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Recipes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Bonuses { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Dead { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Calls { get; } = [];

    public string Guild { get; set; } = "none";
    public int Health { get; set; } = 100;
    public int MaxHealth { get; set; } = 100;
    public bool IsArmed { get; set; }
    public double PlayHours { get; set; }
    public Attitude Attitude { get; set; } = Attitude.Neutral;
    public Dictionary<string, int> Scores { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Talks { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>"npc/id" or "id" of the speaker, exactly as the rule writes it.</summary>
    public Dictionary<string, int> Dialogues { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Repeated { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int Minute { get; set; } = 720;
    public string Activity { get; set; } = "stand";
    public double Luck { get; set; } = 0.5;

    public int AmountOf(string item) => Bag.GetValueOrDefault(item);
    public bool Wears(string item) => Worn.Contains(item);
    public int ValueOf(PlayerAttribute attribute) => Stats.GetValueOrDefault(attribute);
    public bool Knows(string recipe) => Recipes.Contains(recipe);
    public bool HasBonus(string bonus) => Bonuses.Contains(bonus);
    public int AffinityOf(string npc) => Affinities.GetValueOrDefault(npc);
    public int ReputationIn(string community) => Reputations.GetValueOrDefault(community);
    public bool IsDead(string npc) => Dead.Contains(npc);
    public bool IsLeader { get; set; }
    public MissionState StateOf(string mission) => States.GetValueOrDefault(mission);
    public int ScoreOf(string npc) => Scores.GetValueOrDefault(npc);
    public int TalksWith(string npc) => Talks.GetValueOrDefault(npc);
    public bool CanStart(string mission) => StateOf(mission) == MissionState.None || (StateOf(mission) == MissionState.Done && Repeated.Contains(mission));
    /// <summary>Set by hand or recorded by a talk, with anybody.</summary>
    public int TimesSaid(string dialogue) => Dialogues.GetValueOrDefault(dialogue)
        + Facts.Where(fact => fact.Key.StartsWith("said:", StringComparison.Ordinal) && fact.Key.EndsWith("/" + dialogue, StringComparison.OrdinalIgnoreCase)).Sum(fact => fact.Value);
    public int Recall(string fact) => Facts.GetValueOrDefault(fact);
    public TimeSpan? TimeSince(string fact) => Ages.TryGetValue(fact, out TimeSpan age) ? age : null;
    public double Roll() => Luck;

    public void Give(string item, int amount) => Bag[item] = AmountOf(item) + amount;
    public void Take(string item, int amount) => Bag[item] = AmountOf(item) - amount;
    public void ChangeAffinity(string npc, int amount) => Affinities[npc] = AffinityOf(npc) + amount;
    public void ChangeReputation(string community, int amount) => Reputations[community] = ReputationIn(community) + amount;

    public void Remember(string fact, int value)
    {
        Facts[fact] = value;
        Ages[fact] = TimeSpan.Zero;
    }

    public void Forget(string fact)
    {
        Facts.Remove(fact);
        Ages.Remove(fact);
    }

    public void ForgetDialogue(string dialogue) => Dialogues.Remove(dialogue);
    public void StartMission(string mission) => States[mission] = MissionState.Active;
    public void FinishMission(string mission) => States[mission] = MissionState.Done;
    public void AbandonMission(string mission) => States.Remove(mission);
    public void Apply(IReadOnlyList<ItemEffect> effects) => Calls.AddRange(effects.Select(effect => effect.GetType().Name));
    public void Join(string guild) => Guild = guild;
    public void Teleport(Position position, float angle) => Calls.Add("teleport");
    public void OpenMarket(string market) => Calls.Add($"market {market}");
    public void Attack() => Calls.Add("attack");
    public void Notice(string text) => Calls.Add("notice " + text);
    public void Shout(string text) => Calls.Add("shout " + text);
    public void AnimateNpc(string animation) => Calls.Add("npc " + animation);
    public void AnimatePlayer(string animation) => Calls.Add("player " + animation);

    public int Level { get; set; }
    public int Points { get; set; }
    public Dictionary<string, int> Fines { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, int> Wages { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Rooms { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsIll { get; set; }
    public bool HasHorse { get; set; }
    public int FineIn(string community) => Fines.GetValueOrDefault(community);
    public int WageIn(string community) => Wages.GetValueOrDefault(community);
    public bool Rents(string room) => Rooms.Contains(room);
    public void Earn(int experience) => Calls.Add($"experience {experience}");
    public void ChangePoints(int amount) => Points += amount;
    public void PayWage() => Wages.Remove("");

    public HashSet<string> Areas { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Beasts { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool IsIn(string area) => Areas.Contains(area);
    public bool AreBeastsHere(string visit) => Beasts.Contains(visit);
    public int BountiesOf(string visit) => Recall("bounty:" + visit);
    public void PayBounty(string visit) => Forget("bounty:" + visit);

    public void PayFine()
    {
        Take("ITMI_GOLD", FineIn(""));
        Fines.Remove("");
    }

    public void Imprison() => Calls.Add("jail");
    public void Cure() => IsIll = false;
    public void Rent(string room) => Rooms.Add(room);
    public void GiveHorse(string npc) => HasHorse = true;

    public bool IsOnPatrol { get; set; }
    public int PocketChance { get; set; } = -1;

    public void StartPatrol(string patrol)
    {
        IsOnPatrol = true;
        Calls.Add("patrol " + patrol);
    }

    public void PickPocket()
    {
        PocketChance = -1;
        Calls.Add("pickpocket");
    }
}
