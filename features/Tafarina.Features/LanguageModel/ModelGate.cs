namespace Tafarina.Features.LanguageModel;

/// <summary>
/// OPT-28 : une requête au modèle à la fois. Quand il est pris, les suivantes attendent dans l'ordre d'arrivée, sauf
/// celles qu'un utilisateur attend (rédaction assistée, RED-04) : elles passent avant les lots suivants d'une analyse de
/// fond. Une attente annulée quitte la file sans prendre le modèle.
/// </summary>
public sealed class ModelGate
{
    private readonly object sync = new();
    private bool busy;
    private readonly LinkedList<TaskCompletionSource> urgent = new(), normal = new();

    /// <summary>Requêtes en attente du modèle (prioritaires, puis de fond).</summary>
    public (int Urgent, int Normal) Waiting
    {
        get { lock (sync) return (urgent.Count, normal.Count); }
    }

    /// <summary>Prend le modèle ; le rendre en libérant le résultat.</summary>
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
