using System.ClientModel;
using AssistenteIA.Core.Infraestrutura;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

namespace AssistenteIA.Core.Configuracao;

/// <summary>
/// Único lugar da aplicação que conhece os provedores concretos.
/// O resto do código depende apenas de <see cref="IChatClient"/>; trocar de provedor é mudar a configuração.
/// </summary>
public static class FabricaClienteIA
{
    public static IChatClient Criar(ConfiguracaoIA configuracao, MonitorDeUso? monitor = null)
    {
        IChatClient provedor = configuracao.Provedor switch
        {
            ProvedorIA.Simulado => new ClienteIASimulado(),

            ProvedorIA.Ollama => new OllamaApiClient(
                new Uri(configuracao.Endpoint ?? ConfiguracaoIA.EndpointPadraoOllama),
                configuracao.Modelo),

            ProvedorIA.OpenAI => CriarOpenAI(configuracao),

            _ => throw new ArgumentOutOfRangeException(nameof(configuracao), configuracao.Provedor, "Provedor desconhecido."),
        };

        // Pipeline de middlewares (padrão Decorator). O primeiro adicionado é o mais externo:
        //   FunctionInvocation -> MonitorDeUso -> provedor
        // Assim o monitor conta cada ida e volta ao modelo, inclusive as rodadas de chamada de ferramentas.
        var construtor = provedor.AsBuilder()
            .UseFunctionInvocation(configure: f => f.MaximumIterationsPerRequest = 5);

        if (monitor is not null)
            construtor.Use(interno => new ClienteComMonitorDeUso(interno, monitor));

        return construtor.Build();
    }

    private static IChatClient CriarOpenAI(ConfiguracaoIA configuracao)
    {
        if (string.IsNullOrWhiteSpace(configuracao.ChaveApi))
            throw new InvalidOperationException(
                "Defina a variável de ambiente OPENAI_API_KEY para usar o provedor OpenAI.");

        var opcoes = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(configuracao.Endpoint))
            opcoes.Endpoint = new Uri(configuracao.Endpoint);

        return new OpenAI.Chat.ChatClient(configuracao.Modelo, new ApiKeyCredential(configuracao.ChaveApi), opcoes)
            .AsIChatClient();
    }
}
