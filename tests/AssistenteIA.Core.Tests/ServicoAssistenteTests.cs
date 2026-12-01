using AssistenteIA.Core.Dominio;
using AssistenteIA.Core.Servicos;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Tests;

public class ServicoAssistenteTests
{
    private static async Task<string> Juntar(IAsyncEnumerable<string> partes)
    {
        var texto = "";
        await foreach (var parte in partes) texto += parte;
        return texto;
    }

    [Fact]
    public async Task Executa_a_ferramenta_pedida_pelo_modelo_e_devolve_o_resultado_a_ele()
    {
        var falso = new ClienteIAFalso(
            ClienteIAFalso.ChamadaDeFerramenta("ConsultarEstoque", new() { ["produto"] = "ssd" }),
            ClienteIAFalso.Texto("Temos 25 SSDs em estoque."));
        var cliente = falso.AsBuilder().UseFunctionInvocation().Build();
        var assistente = new ServicoAssistente(cliente, new FerramentasLoja(new RepositorioLojaEmMemoria()));

        var resposta = await Juntar(assistente.EnviarAsync("Tem SSD?"));

        Assert.Equal("Temos 25 SSDs em estoque.", resposta);
        Assert.Equal(2, falso.Recebidas.Count); // pergunta + resultado da ferramenta

        var resultado = falso.Recebidas[1].SelectMany(m => m.Contents).OfType<FunctionResultContent>().Single();
        Assert.Contains("SSD NVMe 1TB", resultado.Result?.ToString());
        Assert.Contains("25 unidade(s)", resultado.Result?.ToString());
    }

    [Fact]
    public async Task Guarda_a_conversa_para_a_proxima_pergunta()
    {
        var falso = new ClienteIAFalso(ClienteIAFalso.Texto("Olá!"), ClienteIAFalso.Texto("Você disse oi."));
        var assistente = new ServicoAssistente(falso, new FerramentasLoja(new RepositorioLojaEmMemoria()));

        await Juntar(assistente.EnviarAsync("Oi"));
        await Juntar(assistente.EnviarAsync("O que eu disse?"));

        var segundaChamada = falso.Recebidas[1];
        Assert.Equal(ChatRole.System, segundaChamada[0].Role);
        Assert.Equal(["Oi", "Olá!", "O que eu disse?"], segundaChamada.Skip(1).Select(m => m.Text));
    }

    [Fact]
    public void Limitar_historico_mantem_o_sistema_e_recomeca_numa_pergunta_do_usuario()
    {
        List<ChatMessage> historico =
        [
            new(ChatRole.System, "sistema"),
            new(ChatRole.User, "p1"),
            new(ChatRole.Assistant, "r1"),
            new(ChatRole.User, "p2"),
            new(ChatRole.Assistant, "chamada"),
            new(ChatRole.Tool, "resultado"),
            new(ChatRole.Assistant, "r2"),
        ];

        ServicoAssistente.LimitarHistorico(historico, maximo: 4);

        Assert.Equal(["sistema", "p2", "chamada", "resultado", "r2"], historico.Select(m => m.Text));
    }
}
