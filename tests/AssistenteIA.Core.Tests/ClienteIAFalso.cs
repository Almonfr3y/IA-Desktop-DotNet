using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Tests;

/// <summary>Dublê de teste: devolve respostas pré-programadas e registra o que recebeu.</summary>
public sealed class ClienteIAFalso(params ChatMessage[] respostas) : IChatClient
{
    private readonly Queue<ChatMessage> _respostas = new(respostas);

    public List<List<ChatMessage>> Recebidas { get; } = [];
    public List<ChatOptions?> OpcoesRecebidas { get; } = [];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Recebidas.Add(messages.ToList());
        OpcoesRecebidas.Add(options);
        return Task.FromResult(new ChatResponse(_respostas.Dequeue())
        {
            Usage = new UsageDetails { InputTokenCount = 10, OutputTokenCount = 5 },
        });
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var resposta = await GetResponseAsync(messages, options, cancellationToken);
        foreach (var update in resposta.ToChatResponseUpdates())
            yield return update;
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose() { }

    public static ChatMessage Texto(string texto) => new(ChatRole.Assistant, texto);

    public static ChatMessage ChamadaDeFerramenta(string nome, Dictionary<string, object?> argumentos) =>
        new(ChatRole.Assistant, [new FunctionCallContent("chamada-1", nome, argumentos)]);
}
