using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Infraestrutura;

/// <summary>
/// Implementação de <see cref="IChatClient"/> baseada em regras simples, sem modelo de linguagem.
/// Serve para rodar a aplicação sem internet/GPU e mostra que, graças à abstração, o resto do código
/// não sabe (nem precisa saber) quem está do outro lado.
/// </summary>
public sealed partial class ClienteIASimulado : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var lista = messages.ToList();
        var ultima = lista.Last();

        // 1) Voltou o resultado de uma ferramenta: responde com base nele.
        var resultados = ultima.Contents.OfType<FunctionResultContent>().ToList();
        if (resultados.Count > 0)
        {
            var dados = string.Join(" ", resultados.Select(r => r.Result is JsonElement json ? json.ToString() : r.Result?.ToString()));
            return Responder($"Consultei o sistema da loja: {dados}");
        }

        var texto = ultima.Text;

        // 2) Saída estruturada pedida (triagem).
        if (options?.ResponseFormat is ChatResponseFormatJson)
            return Responder(TriagemPorPalavrasChave(texto));

        // 3) Ferramentas disponíveis e a pergunta combina com uma delas: pede para chamar.
        var ferramentas = options?.Tools?.Select(t => t.Name).ToHashSet() ?? new HashSet<string>();
        var numeroPedido = NumeroDePedido().Match(texto);
        if (ferramentas.Contains("ConsultarPedido") && numeroPedido.Success && texto.Contains("pedido", StringComparison.OrdinalIgnoreCase))
            return PedirFerramenta("ConsultarPedido", new() { ["numero"] = int.Parse(numeroPedido.Value) });

        if (ferramentas.Contains("ConsultarEstoque") && PerguntaSobreProduto().IsMatch(texto))
            return PedirFerramenta("ConsultarEstoque", new() { ["produto"] = texto });

        // 4) Pedido de resumo: pega as primeiras frases do texto.
        if (lista.FirstOrDefault(m => m.Role == ChatRole.System)?.Text.Contains("Resuma") == true)
        {
            var frases = Frases().Split(texto.Replace("<texto>", "").Replace("</texto>", ""))
                .Select(f => f.Trim()).Where(f => f.Length > 0).Take(3);
            return Responder(string.Join("\n", frases.Select(f => "• " + f)));
        }

        return Responder("(Modo simulado) Posso consultar estoque e pedidos. Ex.: \"Tem SSD em estoque?\" ou \"Como está o pedido 1001?\"");
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var resposta = await GetResponseAsync(messages, options, cancellationToken);
        var mensagem = resposta.Messages[0];

        if (mensagem.Contents.OfType<FunctionCallContent>().Any())
        {
            yield return new ChatResponseUpdate(ChatRole.Assistant, mensagem.Contents);
            yield break;
        }

        // Simula o efeito de "digitação" do streaming, palavra por palavra.
        foreach (var palavra in Regex.Split(mensagem.Text, @"(?<=\s)"))
        {
            await Task.Delay(30, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, palavra);
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }

    private static Task<ChatResponse> Responder(string texto) =>
        Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, texto)));

    private static Task<ChatResponse> PedirFerramenta(string nome, Dictionary<string, object?> argumentos) =>
        Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
            [new FunctionCallContent(Guid.NewGuid().ToString("N"), nome, argumentos)])));

    private static string TriagemPorPalavrasChave(string texto)
    {
        var t = texto.ToLowerInvariant();
        var (categoria, prioridade) =
            t.Contains("cobr") || t.Contains("boleto") || t.Contains("reembolso") || t.Contains("pix") ? ("Financeiro", "Alta")
            : t.Contains("defeito") || t.Contains("não liga") || t.Contains("quebr") || t.Contains("queim") ? ("Defeito", "Alta")
            : t.Contains("entreg") || t.Contains("atras") || t.Contains("rastre") ? ("Entrega", "Media")
            : t.Contains("obrigad") || t.Contains("parabéns") || t.Contains("ótimo") ? ("Elogio", "Baixa")
            : t.Contains('?') ? ("Duvida", "Baixa")
            : ("Outro", "Baixa");

        var sentimento = categoria == "Elogio" ? "positivo" : prioridade == "Alta" ? "negativo" : "neutro";

        return JsonSerializer.Serialize(new
        {
            categoria,
            prioridade,
            sentimento,
            resumo = texto.Length > 120 ? texto[..120] + "..." : texto,
            precisaDeHumano = prioridade == "Alta",
            respostaSugerida = "Olá! Recebemos sua mensagem e nossa equipe já está verificando. Retornaremos em breve.",
        });
    }

    [GeneratedRegex(@"\b\d{3,6}\b")]
    private static partial Regex NumeroDePedido();

    [GeneratedRegex(@"estoque|pre[çc]o|quanto custa|tem\b|dispon[ií]vel", RegexOptions.IgnoreCase)]
    private static partial Regex PerguntaSobreProduto();

    [GeneratedRegex(@"(?<=[.!?])\s+")]
    private static partial Regex Frases();
}
