using System.Windows;
using System.Windows.Threading;

namespace AssistenteIA.Wpf;

public partial class App : Application
{
    // Última barreira: um erro inesperado vira mensagem para o usuário em vez de fechar o programa.
    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "Erro inesperado", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
