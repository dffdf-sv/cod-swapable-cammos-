using System.IO;
using System.Text.Json;

namespace MW4CamoStudio;

public sealed class LibraryService
{
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public string RootPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MW4CamoStudio");

    public string ImageDirectory => Path.Combine(RootPath, "Camos");
    private string DataPath => Path.Combine(RootPath, "library.json");

    public LibraryService()
    {
        Directory.CreateDirectory(ImageDirectory);
    }

    public LibraryData Load()
    {
        try
        {
            if (!File.Exists(DataPath))
                return new LibraryData();

            var json = File.ReadAllText(DataPath);
            return JsonSerializer.Deserialize<LibraryData>(json) ?? new LibraryData();
        }
        catch
        {
            return new LibraryData();
        }
    }

    public void Save(LibraryData data)
    {
        Directory.CreateDirectory(RootPath);
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        var tempPath = DataPath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, DataPath, true);
    }

    public CamoItem ImportImage(string sourcePath)
    {
        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        var allowed = new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff" };
        if (!allowed.Contains(extension))
            throw new InvalidOperationException("Choose a PNG, JPG, BMP, GIF or TIFF image.");

        var id = Guid.NewGuid().ToString("N");
        var destination = Path.Combine(ImageDirectory, id + extension);
        File.Copy(sourcePath, destination, false);

        return new CamoItem
        {
            Id = id,
            Name = Path.GetFileNameWithoutExtension(sourcePath),
            ImagePath = destination
        };
    }

    public void DeleteImage(CamoItem item)
    {
        try
        {
            var fullPath = Path.GetFullPath(item.ImagePath);
            var ownedRoot = Path.GetFullPath(ImageDirectory) + Path.DirectorySeparatorChar;
            if (fullPath.StartsWith(ownedRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch
        {
            // A missing or inaccessible preview image should not block library cleanup.
        }
    }
}