using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Servicos;

public enum CategoriaChamado { Defeito, Entrega, Financeiro, Duvida, Elogio, Outro }

public enum Prioridade { Baixa, Media, Alta }

/// <summary>
/// Formato que o modelo é obrigado a seguir. A biblioteca gera um JSON Schema a partir deste record
/// e desserializa a resposta direto para ele: nada de "parsear texto livre".
/// </summary>
[Description("Resultado da triagem de uma mensagem de cliente.")]
public sealed record ResultadoTriagem(
    [property: Description("Categoria do problema relatado.")] CategoriaChamado Categoria,
    [property: Description("Urgência: Alta para produto parado, cobrança indevida ou cliente muito insatisfeito.")] Prioridade Prioridade,
    [property: Description("Sentimento do cliente em uma palavra: positivo, neutro ou negativo.")] string Sentimento,
    [property: Description("Resumo do pedido do cliente em uma frase.")] string Resumo,
    [property: Description("Se o caso deve ir para um atendente humano.")] bool PrecisaDeHumano,
    [property: Description("Sugestão de resposta curta e educada para o cliente.")] string RespostaSugerida);

/// <summary>A IA devolveu algo fora do formato esperado.</summary>
public sealed class RespostaInvalidaDaIAException(string respostaBruta)
    : Exception("A IA respondeu em um formato inesperado.")
{
    public string RespostaBruta { get; } = respostaBruta;
}

/// <summary>Classifica mensagens de clientes usando saída estruturada (structured output).</summary>
public sealed class ServicoTriagem(IChatClient cliente)
{
    public const int TamanhoMaximo = 4_000;

    private const string Instrucoes = """
        Você faz a triagem das mensagens recebidas pelo suporte da loja "PC Peças".
        Classifique a mensagem do cliente seguindo exatamente o esquema pedido.
        A resposta sugerida deve estar em português do Brasil e não pode prometer reembolso nem prazo.
        """;

    private static readonly JsonSerializerOptions OpcoesJson = CriarOpcoesJson();

    public async Task<ResultadoTriagem> ClassificarAsync(string mensagemDoCliente, CancellationToken cancelamento = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mensagemDoCliente);
        if (mensagemDoCliente.Length > TamanhoMaximo)
            throw new ArgumentException($"A mensagem deve ter no máximo {TamanhoMaximo} caracteres.", nameof(mensagemDoCliente));

        List<ChatMessage> mensagens =
        [
            new(ChatRole.System, Instrucoes),
            new(ChatRole.User, mensagemDoCliente),
        ];

        var resposta = await cliente.GetResponseAsync<ResultadoTriagem>(
            mensagens, OpcoesJson, new ChatOptions { Temperature = 0 }, cancellationToken: cancelamento);

        if (!resposta.TryGetResult(out var resultado) || resultado is null)
            throw new RespostaInvalidaDaIAException(resposta.Text);

        return AplicarRegrasDeNegocio(resultado);
    }

    /// <summary>
    /// A IA sugere; regras determinísticas decidem. Casos sensíveis vão sempre para um humano,
    /// independentemente do que o modelo respondeu.
    /// </summary>
    public static ResultadoTriagem AplicarRegrasDeNegocio(ResultadoTriagem resultado)
    {
        var casoSensivel = resultado.Categoria == CategoriaChamado.Financeiro
                           || resultado.Prioridade == Prioridade.Alta;

        return casoSensivel ? resultado with { PrecisaDeHumano = true } : resultado;
    }

    private static JsonSerializerOptions CriarOpcoesJson()
    {
        var opcoes = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };
        opcoes.Converters.Add(new JsonStringEnumConverter());
        opcoes.MakeReadOnly();
        return opcoes;
    }
}
