using System.Text.Json;
using Wtt.Infrastructure.Diagnostics;

namespace Wtt.App.Windowing;

/// <summary>
/// The placement in <c>window.json</c> beside the data file — window bounds only, nothing about the person's time —
/// written whole at close and read before the window first shows. Never in the data file, so a release without this
/// feature still opens that file, and it goes with the data folder at uninstall.
/// </summary>
internal sealed class WindowPlacementFile(string path, ErrorLog log) : IWindowPlacements
{
    /// <summary>Far beyond any desktop: a value outside it is not a placement this App wrote.</summary>
    private const int Farthest = 100_000;

    private static readonly JsonWriterOptions Indented = new() { Indented = true };

    public WindowPlacement? Read()
    {
        try
        {
            if (!File.Exists(path))
            {
                return null;
            }

            using var json = JsonDocument.Parse(File.ReadAllBytes(path));
            var placement = Parse(json.RootElement);
            if (placement is null)
            {
                log.Write($"{path} holds no valid window placement; the window opens at its first size");
            }

            return placement;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or JsonException)
        {
            log.Write($"{path} could not be read; the window opens at its first size", failure);
            return null;
        }
    }

    public void Save(WindowPlacement placement)
    {
        var written = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var file = File.Create(written))
            using (var json = new Utf8JsonWriter(file, Indented))
            {
                json.WriteStartObject();
                json.WriteNumber("left", placement.Normal.Left);
                json.WriteNumber("top", placement.Normal.Top);
                json.WriteNumber("width", placement.Normal.Width);
                json.WriteNumber("height", placement.Normal.Height);
                json.WriteBoolean("maximized", placement.Maximized);
                json.WriteEndObject();
            }

            File.Move(written, path, overwrite: true);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            log.Write($"The window placement could not be written to {path}", failure);
        }
    }

    private static WindowPlacement? Parse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !Coordinate(root, "left", out var left)
            || !Coordinate(root, "top", out var top)
            || !Coordinate(root, "width", out var width)
            || !Coordinate(root, "height", out var height)
            || !root.TryGetProperty("maximized", out var maximized)
            || maximized.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
            || width <= 0
            || height <= 0)
        {
            return null;
        }

        return new WindowPlacement(new Rectangle(left, top, width, height), maximized.GetBoolean());
    }

    private static bool Coordinate(JsonElement root, string name, out int value)
    {
        value = 0;
        return root.TryGetProperty(name, out var property)
            && property.ValueKind == JsonValueKind.Number
            && property.TryGetInt32(out value)
            && Math.Abs(value) <= Farthest;
    }
}
