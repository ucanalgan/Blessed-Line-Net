using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace BlessedLine.Desktop.Island;

/// <summary>The trial's own few choices, kept apart from BlessedLine's settings.</summary>
internal sealed class IslandPreferences
{
    private static readonly string File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlessedLine Ada", "ada.json");

    public CompactView Compact { get; set; } = CompactView.Quota;
    /// <summary>Show the rest while the pointer is on it.</summary>
    public bool Details { get; set; } = true;
    /// <summary>0 left, 1 middle, 2 right.</summary>
    public int Place { get; set; } = 1;

    internal static IslandPreferences Load()
    {
        try { return JsonSerializer.Deserialize<IslandPreferences>(System.IO.File.ReadAllText(File)) ?? new(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    internal void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File)!);
            System.IO.File.WriteAllText(File, JsonSerializer.Serialize(this));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
    }
}
