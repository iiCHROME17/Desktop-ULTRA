using System.IO;
using System.Text.Json;

namespace DesktopUltra;

internal record ShelfBounds(int X, int Y, int Width, int Height);
internal record ShelfData(
    Guid Id, string Title, List<string>? Items = null, ShelfBounds? Bounds = null);

internal static class ShelfStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DesktopUltra",
        "shelves.json");

    public static List<ShelfData> Load()
    {
        try
        {
            return JsonSerializer.Deserialize<List<ShelfData>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return []; // Missing or unreadable
        }
    }
    public static void Delete(Guid id)
    {
        var shelves = Load();
        if (shelves.RemoveAll(s => s.Id == id) > 0) Write(shelves);
    }

    private static void Write(List<ShelfData> shelves)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(shelves));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
            System.Diagnostics.Debug.WriteLine($"Failed to save shelf: {ex.Message}");
        }

    }

    public static void Save(ShelfData shelf)
    {
        var shelves = Load();
        var index = shelves.FindIndex(s => s.Id == shelf.Id);
        if (index < 0) shelves.Add(shelf);
        else shelves[index] = shelf;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(shelves));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save shelf: {ex.Message}");
        }
    }
}