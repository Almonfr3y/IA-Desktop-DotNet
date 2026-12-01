using System.Collections.ObjectModel;
using AssistenteIA.Core.Servicos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AssistenteIA.Wpf.ViewModels;

public partial class MensagemViewModel(string autor, bool doUsuario, string texto = "") : ObservableObject
{
    public string Autor { get; } = autor;
    public bool DoUsuario { get; } = doUsuario;

    [ObservableProperty] private string _texto = texto;
}

public partial class ChatViewModel(ServicoAssistente assistente) : ObservableObject
{
    public ObservableCollection<MensagemViewModel> Mensagens { get; } =
    [
        new("Assistente", false, "Olá! Posso consultar estoque, preços e pedidos da PC Peças."),
    ];

    public IReadOnlyList<string> Sugestoes { get; } =
    [
        "Tem placa de vídeo em estoque?",
        "Como está o pedido 1001?",
        "Quanto custa a memória DDR5?",
    ];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnviarCommand))]
    private string _textoDigitado = "";

    private bool PodeEnviar() => !string.IsNullOrWhiteSpace(TextoDigitado);

    // A UI não trava: o await libera a thread da interface enquanto o modelo responde.
    // IncludeCancelCommand gera o EnviarCancelCommand, ligado ao botão "Parar".
    [RelayCommand(CanExecute = nameof(PodeEnviar), IncludeCancelCommand = true)]
    private async Task Enviar(CancellationToken cancelamento)
    {
        var pergunta = TextoDigitado.Trim();
        TextoDigitado = "";
        Mensagens.Add(new MensagemViewModel("Você", true, pergunta));

        var resposta = new MensagemViewModel("Assistente", false, "…");
        Mensagens.Add(resposta);

        try
        {
            var recebeuAlgo = false;
            await foreach (var parte in assistente.EnviarAsync(pergunta, cancelamento))
            {
                resposta.Texto = recebeuAlgo ? resposta.Texto + parte : parte;
                recebeuAlgo = true;
            }
        }
        catch (OperationCanceledException)
        {
            resposta.Texto += " (interrompido)";
        }
        catch (Exception ex)
        {
            resposta.Texto = "⚠ Não consegui falar com o modelo: " + ex.Message;
        }
    }

    [RelayCommand]
    private void UsarSugestao(string sugestao) => TextoDigitado = sugestao;

    [RelayCommand]
    private void Limpar()
    {
        assistente.Limpar();
        while (Mensagens.Count > 1) Mensagens.RemoveAt(1);
    }
}
