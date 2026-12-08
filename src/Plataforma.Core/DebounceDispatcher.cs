namespace Plataforma.Core;

/// <summary>
/// Agrupa chamadas repetidas: só a última chamada dentro do intervalo executa a ação. Útil para busca
/// enquanto o usuário digita. Cada nova chamada cancela a anterior.
/// </summary>
public sealed class DebounceDispatcher : IDisposable
{
    private CancellationTokenSource? _cts;

    /// <summary>
    /// Espera <paramref name="delay"/> e executa <paramref name="action"/>, a menos que outra chamada (ou o
    /// <see cref="Dispose"/>) a cancele antes. Exceções da ação são propagadas.
    /// </summary>
    /// <param name="delay">Tempo de espera antes de executar.</param>
    /// <param name="action">Ação a executar quando esta chamada vence o debounce.</param>
    /// <returns>Uma tarefa concluída quando a ação termina ou a chamada é cancelada.</returns>
    public async Task DebounceAsync(TimeSpan delay, Func<Task> action)
    {
        var nextCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _cts, nextCts);
        TryCancelAndDispose(previousCts);

        var token = nextCts.Token;

        try
        {
            await Task.Delay(delay, token);
            if (!token.IsCancellationRequested)
            {
                await action();
            }
        }
        catch (TaskCanceledException)
        {
            // Cancelamento por uma chamada mais nova (ou pelo Dispose) é o comportamento esperado do debounce.
            return;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        var cts = Interlocked.Exchange(ref _cts, null);
        TryCancelAndDispose(cts);
    }

    private static void TryCancelAndDispose(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Já descartado por outra chamada: não há mais o que cancelar nem descartar.
            return;
        }

        cts.Dispose();
    }
}
