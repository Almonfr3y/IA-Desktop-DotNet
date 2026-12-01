using AssistenteIA.Core.Servicos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AssistenteIA.Wpf.ViewModels;

public partial class ResumoViewModel(ServicoResumo servico) : ObservableObject
{
    public IReadOnlyList<int> OpcoesDeTopicos { get; } = [2, 3, 4, 5];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ResumirCommand))]
    private string _texto = """
        Ata da reunião de 28/11. A equipe de vendas informou que as placas de vídeo esgotaram em três dias após a promoção de Black Friday.
        O fornecedor prometeu um novo lote para 15/12, mas sem garantia de quantidade. O suporte relatou aumento de 40% nos chamados sobre atraso de entrega,
        a maioria ligada à transportadora da região Sul. Ficou decidido abrir cotação com uma segunda transportadora até sexta-feira.
        O financeiro pediu que reembolsos acima de R$ 1.000 passem por aprovação do gerente. A próxima reunião será em 05/12.
        """;

    [ObservableProperty] private int _topicos = 3;
    [ObservableProperty] private string _resumo = "";

    private bool PodeResumir() => !string.IsNullOrWhiteSpace(Texto);

    [RelayCommand(CanExecute = nameof(PodeResumir), IncludeCancelCommand = true)]
    private async Task Resumir(CancellationToken cancelamento)
    {
        Resumo = "Gerando resumo…";
        try
        {
            Resumo = await servico.ResumirAsync(Texto, Topicos, cancelamento);
        }
        catch (OperationCanceledException)
        {
            Resumo = "Cancelado.";
        }
        catch (Exception ex)
        {
            Resumo = "Falha ao resumir: " + ex.Message;
        }
    }
}
