using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Servicos;

/// <summary>
/// Chat com memória de conversa, respostas em streaming e acesso às ferramentas da loja.
/// </summary>
public sealed class ServicoAssistente
{
    public const string PromptDoSistema = """
        Você é o assistente de atendimento da loja "PC Peças".
        Responda em português do Brasil, de forma curta e educada.
        Para preço, estoque ou situação de pedido, use SEMPRE as ferramentas disponíveis; nunca invente esses dados.
        Se a pergunta não for sobre a loja, diga educadamente que só pode ajudar com assuntos da loja.
        """;

    /// <summary>Limite de mensagens mantidas no histórico (controla custo e tamanho do contexto).</summary>
    public const int MaximoDeMensagens = 20;

    private readonly IChatClient _cliente;
    private readonly ChatOptions _opcoes;
    private readonly List<ChatMessage> _historico = [new(ChatRole.System, PromptDoSistema)];

    public ServicoAssistente(IChatClient cliente, FerramentasLoja ferramentas)
    {
        _cliente = cliente;
        _opcoes = new ChatOptions
        {
            Tools = ferramentas.ComoFerramentas(),
            Temperature = 0.3f,
        };
    }

    public IReadOnlyList<ChatMessage> Historico => _historico;

    /// <summary>Envia a mensagem e devolve a resposta em pedaços, à medida que o modelo gera o texto.</summary>
    public async IAsyncEnumerable<string> EnviarAsync(
        string mensagem, [EnumeratorCancellation] CancellationToken cancelamento = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensagem);

        _historico.Add(new ChatMessage(ChatRole.User, mensagem.Trim()));
        var atualizacoes = new List<ChatResponseUpdate>();

        try
        {
            await foreach (var atualizacao in _cliente.GetStreamingResponseAsync(_historico, _opcoes, cancelamento))
            {
                atualizacoes.Add(atualizacao);
                if (!string.IsNullOrEmpty(atualizacao.Text))
                    yield return atualizacao.Text;
            }
        }
        finally
        {
            if (atualizacoes.Count > 0)
                _historico.AddMessages(atualizacoes);
            else
                _historico.RemoveAt(_historico.Count - 1); // falhou antes de responder: desfaz a pergunta

            LimitarHistorico(_historico, MaximoDeMensagens);
        }
    }

    public void Limpar() => _historico.RemoveRange(1, _historico.Count - 1);

    /// <summary>
    /// Mantém a mensagem de sistema e as mensagens mais recentes. Depois do corte, a conversa sempre recomeça
    /// em uma mensagem do usuário, para não deixar um resultado de ferramenta sem a chamada correspondente.
    /// </summary>
    public static void LimitarHistorico(List<ChatMessage> historico, int maximo)
    {
        var temSistema = historico.Count > 0 && historico[0].Role == ChatRole.System;
        var inicio = temSistema ? 1 : 0;

        while (historico.Count - inicio > maximo
               || (historico.Count > inicio && historico[inicio].Role != ChatRole.User))
        {
            historico.RemoveAt(inicio);
        }
    }
}
