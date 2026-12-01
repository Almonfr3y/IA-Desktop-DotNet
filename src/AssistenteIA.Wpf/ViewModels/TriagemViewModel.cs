using AssistenteIA.Core.Servicos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AssistenteIA.Wpf.ViewModels;

public partial class TriagemViewModel(ServicoTriagem servico) : ObservableObject
{
    public IReadOnlyList<string> Exemplos { get; } =
    [
        "Comprei uma fonte semana passada e ela queimou no primeiro dia. Estou sem computador para trabalhar!",
        "Fui cobrado duas vezes no cartão pelo mesmo pedido. Quero o estorno.",
        "O pedido 1002 ainda não chegou, consigo rastrear?",
        "Chegou tudo certinho e muito bem embalado, parabéns pelo atendimento!",
    ];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClassificarCommand))]
    private string _mensagem = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemResultado))]
    private ResultadoTriagem? _resultado;

    [ObservableProperty] private string _erro = "";

    public bool TemResultado => Resultado is not null;

    private bool PodeClassificar() => !string.IsNullOrWhiteSpace(Mensagem);

    [RelayCommand(CanExecute = nameof(PodeClassificar), IncludeCancelCommand = true)]
    private async Task Classificar(CancellationToken cancelamento)
    {
        Erro = "";
        Resultado = null;
        try
        {
            Resultado = await servico.ClassificarAsync(Mensagem, cancelamento);
        }
        catch (OperationCanceledException)
        {
            Erro = "Classificação cancelada.";
        }
        catch (RespostaInvalidaDaIAException ex)
        {
            Erro = "A IA respondeu fora do formato esperado. Resposta recebida:\n" + ex.RespostaBruta;
        }
        catch (Exception ex)
        {
            Erro = "Falha ao classificar: " + ex.Message;
        }
    }

    [RelayCommand]
    private void UsarExemplo(string exemplo) => Mensagem = exemplo;
}
