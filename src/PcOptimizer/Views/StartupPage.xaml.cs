using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PcOptimizer.Core.Safety;
using PcOptimizer.Core.Startup;

namespace PcOptimizer.Views;

public sealed partial class StartupPage : Page
{
    public StartupPage()
    {
        InitializeComponent();
        AdminInfo.Text = AdminHelper.IsAdministrator()
            ? "Executando como administrador: itens do sistema (HKLM) podem ser alterados."
            : "Sem privilégios de administrador: apenas itens do usuário (HKCU) podem ser alterados.";
        Reload();
    }

    private void Reload()
    {
        StartupList.ItemsSource = StartupManager.List();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Reload();

    private void Enable_Click(object sender, RoutedEventArgs e) => ApplyChange(true);

    private void Disable_Click(object sender, RoutedEventArgs e) => ApplyChange(false);

    private void ApplyChange(bool enabled)
    {
        if (StartupList.SelectedItem is not StartupEntry entry)
        {
            StatusInfo.Text = "Selecione um item da lista.";
            return;
        }

        try
        {
            StartupManager.SetEnabled(entry, enabled);
            StatusInfo.Text = $"'{entry.Name}' {(enabled ? "ativado" : "desativado")}. A alteração foi registrada no histórico e pode ser desfeita.";
            Reload();
        }
        catch (Exception ex)
        {
            StatusInfo.Text = "Não foi possível alterar: " + ex.Message;
        }
    }

    private void RestorePoint_Click(object sender, RoutedEventArgs e)
    {
        var ok = RestorePointService.TryCreate(
            "Ultimate PC Optimizer AI: antes de alterações de inicialização", out var error);
        StatusInfo.Text = ok
            ? "Ponto de restauração criado."
            : "Não foi possível criar o ponto de restauração: " + error;
    }
}
