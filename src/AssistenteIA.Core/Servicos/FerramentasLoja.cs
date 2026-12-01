using System.ComponentModel;
using System.Globalization;
using AssistenteIA.Core.Dominio;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Core.Servicos;

/// <summary>
/// Métodos C# que o modelo pode pedir para executar (tool calling / function calling).
/// O modelo NÃO acessa o banco: ele pede, o nosso código executa e devolve o resultado.
/// As descrições viram o "manual" que o modelo lê para decidir quando chamar cada ferramenta.
/// </summary>
public sealed class FerramentasLoja(IRepositorioLoja repositorio)
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    [Description("Consulta preço e quantidade em estoque de produtos da loja pelo nome.")]
    public string ConsultarEstoque(
        [Description("Nome ou parte do nome do produto, por exemplo 'ssd' ou 'placa de vídeo'.")] string produto)
    {
        var encontrados = repositorio.BuscarProdutos(produto);
        if (encontrados.Count == 0)
            return $"Nenhum produto encontrado para '{produto}'.";

        return string.Join("; ", encontrados.Select(p =>
            $"{p.Nome}: {p.Preco.ToString("C", PtBr)}, " +
            (p.Estoque > 0 ? $"{p.Estoque} unidade(s) em estoque" : "SEM estoque")));
    }

    [Description("Consulta a situação e a previsão de entrega de um pedido pelo número.")]
    public string ConsultarPedido([Description("Número do pedido, por exemplo 1001.")] int numero)
    {
        var pedido = repositorio.BuscarPedido(numero);
        return pedido is null
            ? $"Pedido {numero} não encontrado."
            : $"Pedido {pedido.Numero} de {pedido.Cliente}: status {pedido.Status}, " +
              $"previsão de entrega {pedido.PrevisaoEntrega.ToString("dd/MM/yyyy", PtBr)}, itens: {string.Join(", ", pedido.Itens)}.";
    }

    /// <summary>Converte os métodos em <see cref="AITool"/> que podem ser enviadas ao modelo.</summary>
    public IList<AITool> ComoFerramentas() =>
    [
        AIFunctionFactory.Create(ConsultarEstoque),
        AIFunctionFactory.Create(ConsultarPedido),
    ];
}
