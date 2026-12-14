using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DesktopUltra;

internal class ShelfItem(string filePath)
{
    public string FilePath { get; } = filePath;

    public string Name { get; } = Directory.Exists(filePath)
        ? Path.GetFileName(filePath)
        : Path.GetFileNameWithoutExtension(filePath);

    public ImageSource? Icon { get; } = LoadIcon(filePath);

    private static ImageSource? LoadIcon(string path)
    {
        const uint SHGFI_ICON = 0x100;
        var info = new SHFILEINFO();
        SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), SHGFI_ICON);
        if (info.hIcon == IntPtr.Zero) return null;

        var image = Imaging.CreateBitmapSourceFromHIcon(
            info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        DestroyIcon(info.hIcon);
        return image;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(
        string path, uint attributes, ref SHFILEINFO info, uint size, uint flags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);
}
