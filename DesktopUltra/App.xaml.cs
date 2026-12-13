using System.Configuration;
using System.Data;
using System.Windows;
using H.NotifyIcon;

namespace DesktopUltra;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private TaskbarIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        new ShelfWindow().Show();
        // A TaskbarIcon declared as a resource isn't in the visual tree, so create it explicitly
        _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
        _trayIcon.ForceCreate();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Shutdown();
    }
}
