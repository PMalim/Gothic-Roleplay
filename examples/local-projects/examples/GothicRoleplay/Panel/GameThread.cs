using System.Text.Json;
using GothicRoleplay.Panel.Http;

namespace GothicRoleplay.Panel;

/// <summary>Work given to the game from an HTTP thread. The G2O API may be called only on the game thread.</summary>
internal sealed class GameThread(Action<Action> post)
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    public Task<T> Ask<T>(Func<T> work)
    {
        var answer = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        post(() =>
        {
            try
            {
                answer.SetResult(work());
            }
            catch (Exception error)
            {
                answer.SetException(error);
            }
        });
        return answer.Task.WaitAsync(Patience);
    }

    /// <summary>A sheet for the page, read to the end on the game thread.</summary>
    public Task<JsonElement> Describe(Func<object> work) => Ask(() => PanelReply.Freeze(work()));

    public Task Do(Action work) => Ask(() =>
    {
        work();
        return true;
    });
}
