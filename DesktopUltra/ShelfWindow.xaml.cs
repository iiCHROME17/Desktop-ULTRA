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

namespace DesktopUltra;

/// <summary>
/// Interaction logic for ShelfWindow.xaml
/// </summary>
public partial class ShelfWindow : Window
{
    public ShelfWindow()
    {
        InitializeComponent();
        TitleBar.Text = ShelfStore.LoadTitle() ?? TitleBar.Text;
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
        ShelfStore.SaveTitle(title);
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
    }

}
