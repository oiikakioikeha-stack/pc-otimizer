using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PcOptimizer.Core.Diagnostics;
using PcOptimizer.Core.Hardware;
using PcOptimizer.Core.Monitoring;
using PcOptimizer.Core.Settings;
using PcOptimizer.Core.Startup;

namespace PcOptimizer.Views;

public sealed partial class DashboardPage : Page
{
    private readonly SystemMonitor _monitor = new();

    // Escrito pela thread de monitoramento e lido pela UI: volatile evita valor obsoleto.
    private volatile float _lastRamPercent = -1f;

    public DashboardPage()
    {
        InitializeComponent();
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        _monitor.SampleReady += OnSample;
        _monitor.Start(TimeSpan.FromSeconds(AppSettings.Load().MonitorIntervalSeconds));
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        _monitor.Stop();
        _monitor.SampleReady -= OnSample;
    }

    private void OnSample(LiveSample sample)
    {
        _lastRamPercent = (float)sample.RamPercent;
        DispatcherQueue.TryEnqueue(() =>
        {
            CpuBar.Value = sample.CpuPercent;
            CpuText.Text = $"{sample.CpuPercent:0}%";
            RamBar.Value = sample.RamPercent;
            RamText.Text = $"{sample.RamUsedBytes / 1073741824.0:0.0} / {sample.RamTotalBytes / 1073741824.0:0.0} GB ({sample.RamPercent:0}%)";
        });
    }

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        AnalyzeButton.IsEnabled = false;
        HardwareText.Text = "Analisando hardware...";
        try
        {
            var snapshot = await HardwareAnalyzer.AnalyzeAsync();
            HardwareText.Text = snapshot.ToDisplayText();

            var startup = StartupManager.List();
            double? ramNow = _lastRamPercent >= 0 ? _lastRamPercent : null;
            RenderRecommendations(Diagnostician.Analyze(snapshot, startup, ramNow));
        }
        catch (Exception ex)
        {
            HardwareText.Text = "Falha na análise: " + ex.Message;
        }
        finally
        {
            AnalyzeButton.IsEnabled = true;
        }
    }

    private void RenderRecommendations(IReadOnlyList<Recommendation> recommendations)
    {
        RecommendationsPanel.Children.Clear();

        if (recommendations.Count == 0)
        {
            RecommendationsPanel.Children.Add(new TextBlock
            {
                Text = "Nenhum problema relevante encontrado com os dados disponíveis."
            });
            return;
        }

        foreach (var r in recommendations)
        {
            var color = r.Severity switch
            {
                Severity.Critical => Microsoft.UI.Colors.IndianRed,
                Severity.Warning => Microsoft.UI.Colors.Orange,
                _ => Microsoft.UI.Colors.LightGray
            };

            RecommendationsPanel.Children.Add(new StackPanel
            {
                Spacing = 2,
                Children =
                {
                    new TextBlock
                    {
                        Text = $"[{Diagnostician.Label(r.Severity)}] {r.Title}",
                        Foreground = new SolidColorBrush(color),
                        Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"]
                    },
                    new TextBlock { Text = r.Details, TextWrapping = TextWrapping.Wrap }
                }
            });
        }
    }
}
