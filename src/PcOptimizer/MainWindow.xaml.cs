using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PcOptimizer.Views;

namespace PcOptimizer;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Nav.SelectedItem = Nav.MenuItems[0];
        ContentFrame.Navigate(typeof(DashboardPage));
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag)
            return;

        Type? page = tag switch
        {
            "dashboard" => typeof(DashboardPage),
            "startup" => typeof(StartupPage),
            "assistant" => typeof(AssistantPage),
            "settings" => typeof(SettingsPage),
            _ => null
        };

        if (page is not null && ContentFrame.CurrentSourcePageType != page)
            ContentFrame.Navigate(page);
    }
}
