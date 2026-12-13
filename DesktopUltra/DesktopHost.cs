using Windows.Win32;
using Windows.Win32.Foundation;

namespace DesktopUltra;

internal static class DesktopHost
{
    // Returns the SHELLDLL_DefView window
    //This holds the desktop icons and wallpaper
    public static HWND FindIconHost()
    {
        HWND defView = HWND.Null;
        PInvoke.EnumWindows((top, _) =>
        {
            defView = PInvoke.FindWindowEx(top, HWND.Null,
            "SHELLDLL_DefView", null);
            return defView.IsNull; // keep searching if we haven't found it yet
        }, default);
        return defView;
        
    }
}