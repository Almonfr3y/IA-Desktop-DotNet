namespace AssistenteIA.Core.Configuracao;

/// <summary>Provedores de IA suportados pela aplicação.</summary>
public enum ProvedorIA
{
    /// <summary>Respostas geradas por regras locais. Não precisa de rede nem de modelo (útil para testes e demonstração offline).</summary>
    Simulado,

    /// <summary>Modelo rodando localmente via Ollama (dados não saem da máquina).</summary>
    Ollama,

    /// <summary>API da OpenAI ou qualquer API compatível (Azure OpenAI, LM Studio, Groq...).</summary>
    OpenAI,
}

/// <summary>Configuração do cliente de IA. A chave de API nunca fica no código: vem de variável de ambiente.</summary>
public sealed record ConfiguracaoIA(
    ProvedorIA Provedor,
    string Modelo,
    string? Endpoint = null,
    string? ChaveApi = null)
{
    public const string ModeloPadraoOllama = "llama3.2";
    public const string ModeloPadraoOpenAI = "gpt-4.1-mini";
    public const string EndpointPadraoOllama = "http://localhost:11434";

    /// <summary>
    /// Lê a configuração das variáveis de ambiente:
    /// IA_PROVEDOR (Simulado | Ollama | OpenAI), IA_MODELO, IA_ENDPOINT e OPENAI_API_KEY.
    /// </summary>
    public static ConfiguracaoIA DoAmbiente()
    {
        var provedor = Enum.TryParse<ProvedorIA>(Environment.GetEnvironmentVariable("IA_PROVEDOR"), ignoreCase: true, out var p)
            ? p
            : ProvedorIA.Simulado;

        var modelo = Environment.GetEnvironmentVariable("IA_MODELO");

        return new ConfiguracaoIA(
            provedor,
            string.IsNullOrWhiteSpace(modelo) ? ModeloPadrao(provedor) : modelo,
            Environment.GetEnvironmentVariable("IA_ENDPOINT"),
            Environment.GetEnvironmentVariable("OPENAI_API_KEY"));
    }

    public static string ModeloPadrao(ProvedorIA provedor) => provedor switch
    {
        ProvedorIA.Ollama => ModeloPadraoOllama,
        ProvedorIA.OpenAI => ModeloPadraoOpenAI,
        _ => "simulado",
    };
}
