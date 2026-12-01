using AssistenteIA.Core.Configuracao;
using AssistenteIA.Core.Dominio;
using AssistenteIA.Core.Infraestrutura;
using AssistenteIA.Core.Servicos;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Tests;

public class FerramentasLojaTests
{
    private readonly FerramentasLoja _ferramentas = new(new RepositorioLojaEmMemoria());

    [Fact]
    public void Estoque_ignora_acentos_e_palavras_da_pergunta() =>
        Assert.Contains("Placa de vídeo", _ferramentas.ConsultarEstoque("Tem placa de video em estoque?"));

    [Fact]
    public void Estoque_avisa_quando_produto_esta_zerado() =>
        Assert.Contains("SEM estoque", _ferramentas.ConsultarEstoque("ryzen"));

    [Fact]
    public void Pedido_inexistente_e_informado() =>
        Assert.Equal("Pedido 9999 não encontrado.", _ferramentas.ConsultarPedido(9999));
}

public class ServicoResumoTests
{
    [Fact]
    public async Task Envia_o_texto_delimitado_e_devolve_a_resposta()
    {
        var falso = new ClienteIAFalso(ClienteIAFalso.Texto("• a\n• b"));

        var resumo = await new ServicoResumo(falso).ResumirAsync("Texto longo.", topicos: 2);

        Assert.Equal("• a\n• b", resumo);
        Assert.Contains("<texto>", falso.Recebidas.Single().Last().Text);
    }

    [Fact]
    public async Task Rejeita_texto_grande_demais()
    {
        var texto = new string('a', ServicoResumo.TamanhoMaximo + 1);
        await Assert.ThrowsAsync<ArgumentException>(() => new ServicoResumo(new ClienteIAFalso()).ResumirAsync(texto));
    }
}

/// <summary>A aplicação inteira funciona com o cliente simulado, sem rede.</summary>
public class PipelineSimuladoTests
{
    private readonly MonitorDeUso _monitor = new();
    private readonly IChatClient _cliente;

    public PipelineSimuladoTests() =>
        _cliente = FabricaClienteIA.Criar(new ConfiguracaoIA(ProvedorIA.Simulado, "simulado"), _monitor);

    [Fact]
    public async Task Chat_simulado_consulta_pedido_pela_ferramenta()
    {
        var assistente = new ServicoAssistente(_cliente, new FerramentasLoja(new RepositorioLojaEmMemoria()));

        var texto = "";
        await foreach (var parte in assistente.EnviarAsync("Como está o pedido 1001?")) texto += parte;

        Assert.Contains("Enviado", texto);
        Assert.Contains("04/12/2026", texto);
        Assert.Equal(2, _monitor.Chamadas); // uma para pedir a ferramenta, outra para responder
    }

    [Fact]
    public async Task Triagem_simulada_respeita_o_esquema()
    {
        var resultado = await new ServicoTriagem(_cliente)
            .ClassificarAsync("Fui cobrado duas vezes no boleto, quero reembolso!");

        Assert.Equal(CategoriaChamado.Financeiro, resultado.Categoria);
        Assert.True(resultado.PrecisaDeHumano);
    }

    [Fact]
    public void OpenAI_sem_chave_falha_com_mensagem_clara()
    {
        var erro = Assert.Throws<InvalidOperationException>(
            () => FabricaClienteIA.Criar(new ConfiguracaoIA(ProvedorIA.OpenAI, "gpt-4.1-mini")));
        Assert.Contains("OPENAI_API_KEY", erro.Message);
    }
}
