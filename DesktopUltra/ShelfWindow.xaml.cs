using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Interop;
using Windows.Win32;
using Windows.Win32.Foundation; 
using Windows.Win32.UI.WindowsAndMessaging;
using Windows.Win32.Graphics.Gdi;

namespace DesktopUltra;

/// <summary>
/// Interaction logic for ShelfWindow.xaml
/// </summary>
public partial class ShelfWindow : Window
{
    private ShelfData _shelf;
    internal ShelfWindow(ShelfData shelf)
    {
        InitializeComponent();
        _shelf = shelf;
        TitleBar.Text = shelf.Title;
        ShowItems();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if(e.ClickCount == 2)
        {
            e.Handled = true;
            BeginEdit();
            return;
        }
        DragMove();
    }
    private void BeginEdit()
    {
        TitleEditor.Text = TitleBar.Text;
        TitleBar.Visibility = Visibility.Collapsed;
        TitleEditor.Visibility = Visibility.Visible;

        //Window parented to Explorer so needs win32 focus
        PInvoke.SetFocus((HWND) new WindowInteropHelper(this).Handle);
        Dispatcher.BeginInvoke(new Action(() =>
        {
            TitleEditor.Focus();
            TitleEditor.SelectAll();
        }), DispatcherPriority.Input);
    }

    private void EndEdit(bool save)
    {
        if(TitleEditor.Visibility != Visibility.Visible)
            return;

        TitleEditor.Visibility = Visibility.Collapsed;
        TitleBar.Visibility = Visibility.Visible;

        var title = TitleEditor.Text.Trim();
        if(!save || title.Length == 0) return;

        TitleBar.Text = title;
        _shelf = _shelf with { Title = title };
        ShelfStore.Save(_shelf);
    }

    private void TitleEditor_KeyDown(object sender, KeyEventArgs e)
    {
        if(e.Key == Key.Enter)EndEdit(save: true);
        else if(e.Key == Key.Escape)EndEdit(save: false);
    }

    private void TitleEditor_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        EndEdit(save: true);
    }

    protected override void
    OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        EndEdit(save: true);
        base.OnClosing(e);
    }

    private void Shelf_ContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        PInvoke.SetFocus((HWND) new WindowInteropHelper(this).Handle);
    }

    private void Rename_Click(object sender, RoutedEventArgs e) => BeginEdit();

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        EndEdit(save: false); // Stops OnClosing from saving deleted shelves
        ShelfStore.Delete(_shelf.Id);
        Restore(_shelf.Items ?? []);
        Close();
    }

    private void ShowItems()
    {
        _shelf.Items?.ForEach(p => DesktopIcons.SetHidden(p, true));
        ItemList.ItemsSource = _shelf.Items?.Select(p => new ShelfItem(p)).ToList();
    }

    private static void Restore(IEnumerable<string> paths)
    {
        // Stays hidden if another shelf still holds it
        var held = ShelfStore.Load()
            .SelectMany(s => s.Items ?? [])
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths.Where(p => !held.Contains(p)))
            DesktopIcons.SetHidden(path, false);
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ShelfItem item) return;

        _shelf.Items?.Remove(item.FilePath);
        ShelfStore.Save(_shelf);
        ShowItems();
        Restore([item.FilePath]);
    }
    private void Shelf_DragOver(object sender, DragEventArgs e)
    {
        //Link only: Never move or delete file
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None;
        e.Handled = true;
    }

    private void Shelf_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;

        var items = _shelf.Items ?? [];
        items.AddRange(paths.Except(items, StringComparer.OrdinalIgnoreCase).ToList());
        _shelf = _shelf with { Items = items };
        ShelfStore.Save(_shelf);
        ShowItems();

        e.Effects = DragDropEffects.Link;
        e.Handled = true;
    }

    private void Item_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2) return;
        if ((sender as FrameworkElement)?.DataContext is not ShelfItem item) return;

        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo(item.FilePath) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to open {item.FilePath}: {ex.Message}");
        }
    }
    private void ApplyLayout(HWND hwnd, HWND host)
    {
        if (_shelf.Bounds is not { } b) return;

        // Keep the def position if that monitor is gone
        var saved = new RECT { left = b.X, top = b.Y, right = b.X + b.Width, bottom = b.Y + b.Height };

        if (PInvoke.MonitorFromRect(saved,
            MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONULL).IsNull) return;

        // A child window is positioned relative to parent, not screen
        var origin = new System.Drawing.Point(b.X, b.Y);
        if (!host.IsNull) PInvoke.ScreenToClient(host, ref origin);

        PInvoke.SetWindowPos(hwnd, default, origin.X, origin.Y, b.Width, b.Height,
            SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_EXITSIZEMOVE = 0x0232; // sent after a drag or resize ends
        if (msg == WM_EXITSIZEMOVE) SaveLayout((HWND)hwnd);
        return IntPtr.Zero;
    }

    private void SaveLayout(HWND hwnd)
    {
        if (!PInvoke.GetWindowRect(hwnd, out var r)) return;

        _shelf = _shelf with
        {
            Bounds = new(r.left, r.top, r.right - r.left, r.bottom - r.top)
        };
        ShelfStore.Save(_shelf);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        
        var hwnd = (HWND) new WindowInteropHelper(this).Handle;
        int exStyle = PInvoke.GetWindowLong(hwnd, 
        WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
        PInvoke.SetWindowLong(hwnd, 
        WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, 
        exStyle | (int)WINDOW_EX_STYLE.WS_EX_TOOLWINDOW);
        
        var host = DesktopHost.FindIconHost();
        if (!host.IsNull)
        {
            PInvoke.SetParent(hwnd, host);
        }
        ApplyLayout(hwnd, host);
        ((HwndSource)PresentationSource.FromVisual(this)).AddHook(WndProc);
    }

}
