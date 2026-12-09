using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PcOptimizer.Core.Ai;
using PcOptimizer.Core.Hardware;
using PcOptimizer.Core.Settings;
using Windows.System;

namespace PcOptimizer.Views;

public sealed partial class AssistantPage : Page
{
    private const int MaxHistoryMessages = 20;

    private readonly List<ChatMessage> _history = [];
    private HardwareSnapshot? _hardware;

    public AssistantPage()
    {
        InitializeComponent();
        RefreshProviderInfo();
    }

    private void RefreshProviderInfo()
    {
        try
        {
            ProviderInfo.Text = "Provedor: " + ProviderFactory.Create(AppSettings.Load()).DisplayName;
        }
        catch (AiProviderException ex)
        {
            ProviderInfo.Text = ex.Message;
        }
    }

    private void PromptBox_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            _ = SendAsync();
        }
    }

    private void Send_Click(object sender, RoutedEventArgs e) => _ = SendAsync();

    private async Task SendAsync()
    {
        var text = PromptBox.Text.Trim();
        if (text.Length == 0)
            return;

        PromptBox.Text = string.Empty;
        SendButton.IsEnabled = false;
        Busy.IsActive = true;
        AppendLine($"Você: {text}");

        try
        {
            _hardware ??= await HardwareAnalyzer.AnalyzeAsync();
            var provider = ProviderFactory.Create(AppSettings.Load());

            var messages = new List<ChatMessage> { AssistantPrompt.System(_hardware) };
            messages.AddRange(_history.TakeLast(MaxHistoryMessages));
            messages.Add(new ChatMessage("user", text));

            var reply = await provider.CompleteAsync(messages);

            _history.Add(new ChatMessage("user", text));
            _history.Add(new ChatMessage("assistant", reply));
            AppendLine($"IA: {reply}");
        }
        catch (Exception ex)
        {
            AppendLine($"[erro] {ex.Message}");
        }
        finally
        {
            SendButton.IsEnabled = true;
            Busy.IsActive = false;
            RefreshProviderInfo();
        }
    }

    private void AppendLine(string line)
    {
        OutputBox.Text += line + Environment.NewLine + Environment.NewLine;
    }
}
