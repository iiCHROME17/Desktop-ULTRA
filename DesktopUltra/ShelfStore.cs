using System.IO;
using System.Text.Json;

namespace DesktopUltra;

internal static class ShelfStore
{
    private record ShelfData(string Title);

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DesktopUltra",
        "shelves.json");

        public static string? LoadTitle()
    {
        try
        {
            return JsonSerializer.Deserialize<ShelfData>
            (File.ReadAllText(FilePath))?.Title;
        }
        catch (Exception ex) when (ex is IOException or
        UnauthorizedAccessException or JsonException)
        {
            return null; // Missing or unreadable
        }
    }

    public static void SaveTitle(string title)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp,
            JsonSerializer.Serialize(new ShelfData(title)));
            File.Move(temp, FilePath, overwrite: true);

        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save shelf title: {ex.Message}");
        }
    }
}