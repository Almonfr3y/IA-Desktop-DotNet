using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Infraestrutura;

/// <summary>Acumula consumo de tokens e latência. Custo é requisito não funcional de toda integração com IA.</summary>
public sealed class MonitorDeUso
{
    private long _tokensEntrada;
    private long _tokensSaida;
    private int _chamadas;

    public long TokensEntrada => Interlocked.Read(ref _tokensEntrada);
    public long TokensSaida => Interlocked.Read(ref _tokensSaida);
    public int Chamadas => Volatile.Read(ref _chamadas);
    public TimeSpan UltimaLatencia { get; private set; }

    /// <summary>Disparado sempre que uma chamada ao modelo termina. Pode vir de outra thread.</summary>
    public event EventHandler? Atualizado;

    public void Registrar(UsageDetails? uso, TimeSpan latencia)
    {
        Interlocked.Add(ref _tokensEntrada, uso?.InputTokenCount ?? 0);
        Interlocked.Add(ref _tokensSaida, uso?.OutputTokenCount ?? 0);
        Interlocked.Increment(ref _chamadas);
        UltimaLatencia = latencia;
        Atualizado?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Middleware que mede cada chamada ao modelo (exemplo de <see cref="DelegatingChatClient"/>).</summary>
public sealed class ClienteComMonitorDeUso(IChatClient interno, MonitorDeUso monitor) : DelegatingChatClient(interno)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var cronometro = Stopwatch.StartNew();
        var resposta = await base.GetResponseAsync(messages, options, cancellationToken);
        monitor.Registrar(resposta.Usage, cronometro.Elapsed);
        return resposta;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var cronometro = Stopwatch.StartNew();
        UsageDetails? uso = null;

        await foreach (var atualizacao in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            foreach (var conteudo in atualizacao.Contents.OfType<UsageContent>())
            {
                uso ??= new UsageDetails();
                uso.Add(conteudo.Details);
            }
            yield return atualizacao;
        }

        monitor.Registrar(uso, cronometro.Elapsed);
    }
}
