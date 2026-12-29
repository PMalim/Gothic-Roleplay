using GothicRoleplay.Life;
using GothicRoleplay.Players;

namespace GothicRoleplay;

/// <summary>Bouts of a tournament. Nobody has to die: whoever falls below a quarter of health has lost.</summary>
public sealed partial class Gamemode
{
    private const double BeatenBelow = 0.25;
    private static readonly TimeSpan LongestBout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan BetweenBouts = TimeSpan.FromSeconds(8);

    private void StartBouts()
    {
        server.Events.CharacterDamaged.Subscribe(e =>
        {
            if (e.Victim is Player player && player.Health < player.MaxHealth * BeatenBelow)
            {
                LoseBout(player);
            }
        });
        server.Events.CharacterDied.Subscribe(e =>
        {
            if (e.Victim is Player player)
            {
                LoseBout(player);
            }
        });
    }

    /// <returns>False: it is too late, or the player has already signed up.</returns>
    private bool SignUp(Player player)
    {
        if (happening is not { Definition.Kind: EventKind.Tournament, Bracket: null } state || !TryCharacter(player, out PlayerCharacter? character))
        {
            return false;
        }

        if (!state.Names.TryAdd(character.Key, character.Nickname))
        {
            return false;
        }

        Notify(player, Tr("You are on the list. When it is your turn, you will be led to the ring."));
        return true;
    }

    private void UpdateTournament(EventState state, TimeSpan now)
    {
        Bracket bracket = state.Bracket!;
        if (state.IsFighting && bracket.Pair is { } pair)
        {
            WatchBout(state, pair, now);
        }

        if (state.IsFighting && bracket.Pair is null)
        {
            state.IsFighting = false;
            state.BoutAt = now + BetweenBouts;
        }

        if (state.IsFighting || now < state.BoutAt)
        {
            return;
        }

        if (bracket.Next() is not { } next)
        {
            happening = null;
            TellEverybody(state.Definition.EndText);
            GivePrizes(state, bracket.Places);
            return;
        }

        if (FighterOf(next.One) is not { } one)
        {
            bracket.Lose(next.One);
        }
        else if (FighterOf(next.Other) is not { } other)
        {
            bracket.Lose(next.Other);
        }
        else
        {
            state.IsFighting = true;
            state.BoutAt = now + LongestBout;
            EnterRing(one, state.Definition.Corners[0]);
            EnterRing(other, state.Definition.Corners[1]);
            TellEverybody(Tr($"In the ring: {state.Names[next.One]} and {state.Names[next.Other]}!"));
        }
    }

    private void WatchBout(EventState state, (string One, string Other) pair, TimeSpan now)
    {
        Player? one = FighterOf(pair.One);
        Player? other = FighterOf(pair.Other);
        if (one is null || !IsInRing(one, state.Definition))
        {
            state.Bracket!.Lose(pair.One);
        }
        else if (other is null || !IsInRing(other, state.Definition))
        {
            state.Bracket!.Lose(pair.Other);
        }
        else if (now >= state.BoutAt)
        {
            bool isOneBetter = (double)one.Health / one.MaxHealth >= (double)other.Health / other.MaxHealth;
            state.Bracket!.Lose(isOneBetter ? pair.Other : pair.One);
        }
    }

    private void LoseBout(Player player)
    {
        if (happening is not { IsFighting: true, Bracket: { Pair: { } pair } bracket } || identityKeys.GetValueOrDefault(player.Id) is not { } key || (key != pair.One && key != pair.Other))
        {
            return;
        }

        bracket.Lose(key);
        foreach (string fighter in new[] { pair.One, pair.Other })
        {
            // After the handling of the hit: a fighter who is still alive leaves the ring healthy.
            server.Post(_ =>
            {
                if (FighterOf(fighter) is { } standing)
                {
                    standing.Health = standing.MaxHealth;
                }
                else if (server.Players.FirstOrDefault(fallen => identityKeys.GetValueOrDefault(fallen.Id) == fighter) is { } fallen)
                {
                    RiseIfFallen(fallen);
                }
            });
        }
    }

    private Player? FighterOf(string key) => server.Players.FirstOrDefault(player =>
        identityKeys.GetValueOrDefault(player.Id) == key
        && player is { IsSpawned: true, IsDead: false }
        && director.IsPlaying(player)
        && LifeOf(player) is { Sentence: 0 });

    private void EnterRing(Player player, PointDef corner)
    {
        EndDialogue(player);
        CloseWindow(player);
        if (rides.TryGetValue(player.Id, out Ride? ride))
        {
            Release(ride, false);
        }

        MoveTo(player, corner);
        player.Health = player.MaxHealth;
        Notify(player, Tr("Fight! Whoever falls below a quarter of health or leaves the ring has lost."));
    }

    private static bool IsInRing(Player player, TownEvent tournament)
    {
        PointDef one = tournament.Corners[0];
        PointDef other = tournament.Corners[1];
        var middle = new Position((one.X + other.X) / 2, (one.Y + other.Y) / 2, (one.Z + other.Z) / 2);
        return Flat(player.Position, middle) <= tournament.Ring;
    }
}
