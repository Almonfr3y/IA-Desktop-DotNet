using System.Windows;
using AssistenteIA.Core.Configuracao;
using AssistenteIA.Core.Dominio;
using AssistenteIA.Core.Infraestrutura;
using AssistenteIA.Core.Servicos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.AI;

namespace AssistenteIA.Wpf.ViewModels;

/// <summary>
/// Raiz de composição da tela: monta o cliente de IA a partir da configuração escolhida
/// e entrega os serviços para os ViewModels de cada aba.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly MonitorDeUso _monitor = new();
    private readonly IRepositorioLoja _repositorio = new RepositorioLojaEmMemoria();
    private readonly string? _chaveApi;
    private IChatClient? _cliente;

    [ObservableProperty] private ProvedorIA _provedor;
    [ObservableProperty] private string _modelo;
    [ObservableProperty] private string _endpoint;
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private string _uso = "Nenhuma chamada ainda";
    [ObservableProperty] private ChatViewModel? _chat;
    [ObservableProperty] private TriagemViewModel? _triagem;
    [ObservableProperty] private ResumoViewModel? _resumo;

    public MainViewModel(ConfiguracaoIA configuracaoInicial)
    {
        _provedor = configuracaoInicial.Provedor;
        _modelo = configuracaoInicial.Modelo;
        _endpoint = configuracaoInicial.Endpoint ?? "";
        _chaveApi = configuracaoInicial.ChaveApi; // só vem do ambiente, nunca é digitada nem exibida

        _monitor.Atualizado += (_, _) => Application.Current?.Dispatcher.BeginInvoke(AtualizarUso);
        Aplicar();
    }

    public IReadOnlyList<ProvedorIA> Provedores { get; } = Enum.GetValues<ProvedorIA>();

    partial void OnProvedorChanged(ProvedorIA value)
    {
        Modelo = ConfiguracaoIA.ModeloPadrao(value);
        Endpoint = "";
    }

    [RelayCommand]
    private void Aplicar()
    {
        try
        {
            var configuracao = new ConfiguracaoIA(
                Provedor, Modelo.Trim(), string.IsNullOrWhiteSpace(Endpoint) ? null : Endpoint.Trim(), _chaveApi);

            var novoCliente = FabricaClienteIA.Criar(configuracao, _monitor);
            _cliente?.Dispose();
            _cliente = novoCliente;

            Chat = new ChatViewModel(new ServicoAssistente(_cliente, new FerramentasLoja(_repositorio)));
            Triagem = new TriagemViewModel(new ServicoTriagem(_cliente));
            Resumo = new ResumoViewModel(new ServicoResumo(_cliente));

            Status = Provedor switch
            {
                ProvedorIA.Simulado => "Modo simulado: respostas por regras, sem modelo de IA.",
                ProvedorIA.Ollama => $"Ollama local · modelo {Modelo} · os dados não saem desta máquina.",
                _ => $"OpenAI · modelo {Modelo} · os dados são enviados para a nuvem.",
            };
        }
        catch (Exception ex)
        {
            Status = "Não foi possível configurar: " + ex.Message;
        }
    }

    private void AtualizarUso() =>
        Uso = $"{_monitor.Chamadas} chamada(s) ao modelo · tokens: {_monitor.TokensEntrada} entrada / " +
              $"{_monitor.TokensSaida} saída · última: {_monitor.UltimaLatencia.TotalMilliseconds:N0} ms";
}
