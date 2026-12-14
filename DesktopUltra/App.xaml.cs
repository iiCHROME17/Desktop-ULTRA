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

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--watch", var id])
        {
            await WaitForExit(int.Parse(id));
            RestoreAll();
            Shutdown();
            return;
        }
        System.Diagnostics.Process.Start(
            Environment.ProcessPath!, ["--watch", Environment.ProcessId.ToString()]);
        var shelves = ShelfStore.Load();
        if (shelves.Count == 0) CreateShelf();
        else shelves.ForEach(Open);
        //new ShelfWindow().Show();
        // A TaskbarIcon declared as a resource isn't in the visual tree, so create it explicitly
        _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
        _trayIcon.ForceCreate();
    }

    private static async Task WaitForExit(int processId)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            await process.WaitForExitAsync();
        }
        catch (ArgumentException) { } //already gone
    }
    private static void RestoreAll()
    {
        foreach (var path in ShelfStore.Load().SelectMany(s => s.Items ?? []))
            DesktopIcons.SetHidden(path, false);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        RestoreAll(); // Windows is logging off or shutting down
        base.OnSessionEnding(e);
    }

    private static void Open(ShelfData shelf) => new ShelfWindow(shelf).Show();

    private static void CreateShelf()
    {
        var shelf = new ShelfData(Guid.NewGuid(), "New Shelf");
        ShelfStore.Save(shelf);
        Open(shelf);
    }

    private void NewShelf_Click(object sender, RoutedEventArgs e) => CreateShelf();

    protected override void OnExit(ExitEventArgs e)
    {
        RestoreAll();
        _trayIcon?.Dispose();
        base.OnExit(e);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Shutdown();
    }
}
