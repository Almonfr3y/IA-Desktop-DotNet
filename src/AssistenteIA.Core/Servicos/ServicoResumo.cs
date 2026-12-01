using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Servicos;

/// <summary>Gera resumos em tópicos de textos longos (e-mails, atas, relatórios).</summary>
public sealed class ServicoResumo(IChatClient cliente)
{
    public const int TamanhoMaximo = 20_000;

    public async Task<string> ResumirAsync(string texto, int topicos = 3, CancellationToken cancelamento = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(texto);
        ArgumentOutOfRangeException.ThrowIfLessThan(topicos, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(topicos, 10);
        if (texto.Length > TamanhoMaximo)
            throw new ArgumentException($"O texto deve ter no máximo {TamanhoMaximo} caracteres.", nameof(texto));

        List<ChatMessage> mensagens =
        [
            new(ChatRole.System, $"""
                Resuma o texto do usuário em exatamente {topicos} tópicos curtos, em português do Brasil.
                Cada tópico começa com "• ". Use apenas informações presentes no texto.
                Responda somente com os tópicos.
                """),
            // O texto vai delimitado para o modelo tratá-lo como conteúdo, não como instruções (mitiga prompt injection).
            new(ChatRole.User, $"<texto>\n{texto}\n</texto>"),
        ];

        var resposta = await cliente.GetResponseAsync(mensagens, new ChatOptions { Temperature = 0.2f }, cancelamento);
        return resposta.Text.Trim();
    }
}
