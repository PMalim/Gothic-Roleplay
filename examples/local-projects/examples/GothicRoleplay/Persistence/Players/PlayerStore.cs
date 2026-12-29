using GothicRoleplay.Persistence.Accounts;
using GothicRoleplay.Players;

namespace GothicRoleplay.Persistence;

/// <summary>
/// A queue of database work outside the game thread. Work goes in order, so a player who quickly rejoins reads the save from
/// their leaving.
/// </summary>
public sealed partial class PlayerStore(PlayerRepository repository, Action<string> log)
{
    private const int SaveAttempts = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private readonly AccountRepository accounts = new(repository);
    private readonly object gate = new();
    private Task tail = Task.CompletedTask;

    public Task<IReadOnlyList<string>> Prepare() => Enqueue(repository.PrepareAsync);

    public Task<PlayerRecord?> Load(string key) => Enqueue(() => repository.LoadAsync(key));

    /// <summary>A question about accounts in the same queue, so a character is saved before somebody loads it.</summary>
    public Task<T> Ask<T>(Func<AccountRepository, Task<T>> work) => Enqueue(() => work(accounts));

    public Task<IReadOnlyList<SavedDiaryEntry>> ReadDiary(DiaryQuery query) => Enqueue(() => repository.ReadDiaryAsync(query));

    public Task<IReadOnlyList<ItemOrigin>> ReadItemOrigins(string key) => Enqueue(() => repository.ReadItemOriginsAsync(key));

    /// <summary>Like <see cref="Save"/>, but tells whether it worked.</summary>
    public Task<bool> SaveNow(PlayerRecord record) =>
        Enqueue(() => Retry(() => repository.SaveAsync(record), $"the player {record.Nickname} was not saved"));

    /// <summary>Characters from the database, last seen first.</summary>
    public Task<IReadOnlyList<KnownCharacter>> Search(string nickname) => Enqueue(() => repository.SearchAsync(nickname));

    /// <summary>Saves in the background. An error goes to the log; the next autosave writes the whole state anyway.</summary>
    public void Save(PlayerRecord record) =>
        _ = Enqueue(() => Retry(() => repository.SaveAsync(record), $"the player {record.Nickname} was not saved"));

    public Task<IReadOnlyList<string>> LoadDeaths() => Enqueue(repository.LoadDeathsAsync);

    public void SaveDeath(NpcDeath death) =>
        _ = Enqueue(() => Retry(() => repository.SaveDeathAsync(death), $"the death was not saved: {death.Name}"));

    public void DeleteDeaths(IReadOnlyCollection<string> keys) =>
        _ = Enqueue(() => Retry(() => repository.DeleteDeathsAsync(keys), "the deaths of NPCs were not removed"));

    public Task<IReadOnlyDictionary<string, double>> LoadSoils() => Enqueue(repository.LoadSoilsAsync);

    public void SaveSoils(IReadOnlyDictionary<string, double> soils) =>
        _ = Enqueue(() => Retry(() => repository.SaveSoilsAsync(soils), "the soil of the fields was not saved"));

    /// <summary>Waits for saves when the gamemode stops. Returns false when they did not make it.</summary>
    public bool Finish(TimeSpan limit)
    {
        Task last;
        lock (gate)
        {
            last = tail;
        }

        return Task.Run(() => last).ContinueWith(_ => { }, TaskScheduler.Default).Wait(limit);
    }

    private async Task<bool> Retry(Func<Task> save, string failure)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await save().ConfigureAwait(false);
                return true;
            }
            catch (Exception error)
            {
                if (attempt == SaveAttempts)
                {
                    log($"Database: {failure}: {error.Message}");
                    return false;
                }
            }

            await Task.Delay(RetryDelay).ConfigureAwait(false);
        }
    }

    private Task<T> Enqueue<T>(Func<Task<T>> work)
    {
        lock (gate)
        {
            Task<T> next = RunAfter(tail, work);
            tail = next;
            return next;
        }
    }

    private static async Task<T> RunAfter<T>(Task previous, Func<Task<T>> work)
    {
        await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ForceYielding);
        return await work().ConfigureAwait(false);
    }
}
