using System.Windows;
using System.Windows.Controls;
using AssistenteIA.Core.Configuracao;
using AssistenteIA.Wpf.ViewModels;

namespace AssistenteIA.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(ConfiguracaoIA.DoAmbiente());
    }

    // Rolagem automática enquanto a resposta chega em streaming (comportamento puramente visual).
    private void Conversa_ScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange > 0)
            ((ScrollViewer)sender).ScrollToEnd();
    }
}
