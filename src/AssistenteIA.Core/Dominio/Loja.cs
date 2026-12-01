namespace AssistenteIA.Core.Dominio;

public sealed record Produto(string Codigo, string Nome, decimal Preco, int Estoque);

public enum StatusPedido { AguardandoPagamento, EmSeparacao, Enviado, Entregue, Cancelado }

public sealed record Pedido(int Numero, string Cliente, StatusPedido Status, DateOnly PrevisaoEntrega, IReadOnlyList<string> Itens);

/// <summary>Fonte de dados da aplicação. Em um sistema real seria um banco de dados ou uma API.</summary>
public interface IRepositorioLoja
{
    IReadOnlyList<Produto> BuscarProdutos(string termo);
    Pedido? BuscarPedido(int numero);
}

/// <summary>Repositório em memória com dados fictícios de uma loja de peças de computador.</summary>
public sealed class RepositorioLojaEmMemoria : IRepositorioLoja
{
    private static readonly Produto[] Produtos =
    [
        new("P001", "Placa de vídeo RTX 5060 8GB", 2399.90m, 4),
        new("P002", "Processador Ryzen 7 9700X", 1899.00m, 0),
        new("P003", "Memória RAM DDR5 32GB (2x16GB)", 749.90m, 12),
        new("P004", "SSD NVMe 1TB", 459.90m, 25),
        new("P005", "Fonte 750W 80 Plus Gold", 629.00m, 7),
        new("P006", "Mouse sem fio", 189.90m, 31),
        new("P007", "Teclado mecânico ABNT2", 349.90m, 0),
    ];

    private static readonly Pedido[] Pedidos =
    [
        new(1001, "Ana Souza", StatusPedido.Enviado, new DateOnly(2026, 12, 4), ["Placa de vídeo RTX 5060 8GB"]),
        new(1002, "Bruno Lima", StatusPedido.AguardandoPagamento, new DateOnly(2026, 12, 10), ["SSD NVMe 1TB", "Mouse sem fio"]),
        new(1003, "Carla Dias", StatusPedido.Entregue, new DateOnly(2026, 11, 28), ["Fonte 750W 80 Plus Gold"]),
    ];

    private static readonly HashSet<string> PalavrasIgnoradas =
        ["tem", "que", "para", "com", "uma", "voces", "estoque", "preco", "quanto", "custa", "disponivel", "qual", "quais"];

    public IReadOnlyList<Produto> BuscarProdutos(string termo)
    {
        if (string.IsNullOrWhiteSpace(termo))
            return [];

        var palavras = Normalizar(termo)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => p.Length >= 3 && !PalavrasIgnoradas.Contains(p))
            .ToArray();

        return Produtos
            .Where(p => palavras.Any(palavra => Normalizar(p.Nome).Contains(palavra)))
            .ToList();
    }

    public Pedido? BuscarPedido(int numero) => Pedidos.FirstOrDefault(p => p.Numero == numero);

    private static string Normalizar(string texto)
    {
        var decomposto = texto.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        return new string(decomposto
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? c : ' ')
            .ToArray());
    }
}
