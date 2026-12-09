using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PcOptimizer.Core.Safety;
using PcOptimizer.Core.Settings;

namespace PcOptimizer.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        LoadValues();
    }

    private void LoadValues()
    {
        var s = AppSettings.Load();
        ProviderBox.SelectedIndex = s.Provider == "openai" ? 1 : 0;
        OllamaUrlBox.Text = s.OllamaUrl;
        OllamaModelBox.Text = s.OllamaModel;
        OpenAiUrlBox.Text = s.OpenAiBaseUrl;
        OpenAiModelBox.Text = s.OpenAiModel;
        IntervalBox.Text = s.MonitorIntervalSeconds.ToString();
        StatusInfo.Text = ApiKeyStore.Exists() ? "Uma API key está salva." : "Nenhuma API key salva.";

        var entries = ChangeJournal.ReadAll().TakeLast(15).Reverse().ToList();
        JournalText.Text = entries.Count == 0
            ? "Nenhuma alteração registrada ainda."
            : string.Join(Environment.NewLine, entries.Select(e =>
                $"{e.Timestamp:g} · {e.Area} · {e.Action} · {e.Target} · antes: {e.Before ?? "-"} · depois: {e.After ?? "-"}"));
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var settings = new AppSettings
            {
                Provider = ProviderBox.SelectedIndex == 1 ? "openai" : "ollama",
                OllamaUrl = OllamaUrlBox.Text.Trim(),
                OllamaModel = OllamaModelBox.Text.Trim(),
                OpenAiBaseUrl = OpenAiUrlBox.Text.Trim(),
                OpenAiModel = OpenAiModelBox.Text.Trim(),
                MonitorIntervalSeconds = int.TryParse(IntervalBox.Text, out var seconds)
                    ? Math.Clamp(seconds, 1, 60)
                    : 2
            };
            settings.Save();

            if (!string.IsNullOrWhiteSpace(ApiKeyBox.Password))
            {
                ApiKeyStore.Save(ApiKeyBox.Password.Trim());
                ApiKeyBox.Password = string.Empty;
            }

            StatusInfo.Text = "Configurações salvas. O intervalo do monitoramento vale a partir da próxima abertura do painel.";
        }
        catch (Exception ex)
        {
            StatusInfo.Text = "Erro ao salvar: " + ex.Message;
        }
    }

    private void RemoveKey_Click(object sender, RoutedEventArgs e)
    {
        ApiKeyStore.Delete();
        StatusInfo.Text = "API key removida.";
    }
}
