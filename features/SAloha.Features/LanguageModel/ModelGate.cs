namespace SAloha.Features.LanguageModel;

/// <summary>
/// OPT-28: one request to the model at a time. When it is busy, the next ones wait in order of arrival, except
/// those a user waits for (assisted drafting, RED-04): they go before the next batches of a background
/// analysis. A cancelled wait leaves the queue without taking the model.
/// </summary>
public sealed class ModelGate
{
    private readonly object sync = new();
    private bool busy;
    private readonly LinkedList<TaskCompletionSource> urgent = new(), normal = new();

    /// <summary>Requests waiting for the model (priority ones, then background ones).</summary>
    public (int Urgent, int Normal) Waiting
    {
        get { lock (sync) return (urgent.Count, normal.Count); }
    }

    /// <summary>Takes the model; release it by disposing of the result.</summary>
    public async Task<IDisposable> EnterAsync(bool priority, CancellationToken ct)
    {
        TaskCompletionSource waiter;
        LinkedListNode<TaskCompletionSource> node;
        lock (sync)
        {
            if (!busy)
            {
                busy = true;
                return new Slot(this);
            }
            waiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            node = (priority ? urgent : normal).AddLast(waiter);
        }
        await using (ct.Register(() =>
        {
            lock (sync)
                if (node.List is { } list)
                {
                    list.Remove(node);
                    waiter.TrySetCanceled(ct);
                }
        }))
            await waiter.Task;
        return new Slot(this);
    }

    private void Release()
    {
        lock (sync)
        {
            var next = urgent.First ?? normal.First;
            if (next is null)
            {
                busy = false;
                return;
            }
            next.List!.Remove(next);
            next.Value.TrySetResult();
        }
    }

    private sealed class Slot(ModelGate gate) : IDisposable
    {
        private int released;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref released, 1) == 0) gate.Release();
        }
    }
}
