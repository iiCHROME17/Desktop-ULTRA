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
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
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
