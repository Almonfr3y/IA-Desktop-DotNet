using AssistenteIA.Core.Servicos;

namespace AssistenteIA.Core.Tests;

public class ServicoTriagemTests
{
    private const string JsonDefeito = """
        {"categoria":"Defeito","prioridade":"Media","sentimento":"negativo",
         "resumo":"Mouse parou de funcionar.","precisaDeHumano":false,
         "respostaSugerida":"Sentimos muito! Vamos ajudar."}
        """;

    [Fact]
    public async Task Converte_o_json_do_modelo_no_record_tipado()
    {
        var servico = new ServicoTriagem(new ClienteIAFalso(ClienteIAFalso.Texto(JsonDefeito)));

        var resultado = await servico.ClassificarAsync("Meu mouse parou de funcionar.");

        Assert.Equal(CategoriaChamado.Defeito, resultado.Categoria);
        Assert.Equal(Prioridade.Media, resultado.Prioridade);
        Assert.False(resultado.PrecisaDeHumano);
    }

    [Fact]
    public async Task Envia_um_formato_json_ao_modelo()
    {
        var cliente = new ClienteIAFalso(ClienteIAFalso.Texto(JsonDefeito));

        await new ServicoTriagem(cliente).ClassificarAsync("Meu mouse parou de funcionar.");

        Assert.IsType<Microsoft.Extensions.AI.ChatResponseFormatJson>(cliente.OpcoesRecebidas.Single()!.ResponseFormat);
    }

    [Fact]
    public async Task Caso_financeiro_sempre_vai_para_humano_mesmo_que_a_IA_diga_que_nao()
    {
        const string json = """
            {"categoria":"Financeiro","prioridade":"Baixa","sentimento":"neutro",
             "resumo":"Cobrança em dobro.","precisaDeHumano":false,"respostaSugerida":"Vamos verificar."}
            """;
        var servico = new ServicoTriagem(new ClienteIAFalso(ClienteIAFalso.Texto(json)));

        var resultado = await servico.ClassificarAsync("Fui cobrado duas vezes.");

        Assert.True(resultado.PrecisaDeHumano);
    }

    [Fact]
    public async Task Resposta_fora_do_formato_gera_excecao_com_o_texto_bruto()
    {
        var servico = new ServicoTriagem(new ClienteIAFalso(ClienteIAFalso.Texto("Desculpe, não entendi.")));

        var erro = await Assert.ThrowsAsync<RespostaInvalidaDaIAException>(
            () => servico.ClassificarAsync("Olá"));

        Assert.Contains("não entendi", erro.RespostaBruta);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejeita_mensagem_vazia_sem_chamar_o_modelo(string mensagem)
    {
        var cliente = new ClienteIAFalso();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => new ServicoTriagem(cliente).ClassificarAsync(mensagem));
        Assert.Empty(cliente.Recebidas);
    }
}
