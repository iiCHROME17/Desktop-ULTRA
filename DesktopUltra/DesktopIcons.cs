using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace DesktopUltra;

internal static class DesktopIcons
{
    private static readonly string[] Desktops =
        [
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
        ];

    public static void SetHidden(string path, bool hidden)
    {
        // Only touch desktop items not shelf
        var folder = Path.GetDirectoryName(path) ?? "";
        if (!Desktops.Contains(folder, StringComparer.OrdinalIgnoreCase)) return;

        try
        {
            var current = File.GetAttributes(path);
            // Hidden + System stays invisible even when Explorer shows hidden items
            const FileAttributes flags = FileAttributes.Hidden | FileAttributes.System;
            var wanted = hidden ? current | flags : current & ~flags;
            if (wanted == current) return;

            File.SetAttributes(path, wanted);
            SHChangeNotify(0x1000 /* SHCNE_UPDATEDIR */, 0x1005 /* SHCNF_PATHW, FLUSH */, folder, IntPtr.Zero);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to change {path}: {ex.Message}");
        }
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern void SHChangeNotify(int eventId, uint flags, string item1, IntPtr item2);
}