namespace MW4CamoStudio;

public sealed class CamoItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Untitled camo";
    public string ImagePath { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool IsFavorite { get; set; }
    public DateTime AddedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CamoCollection
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New collection";
    public List<string> CamoIds { get; set; } = [];
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LibraryData
{
    public List<CamoItem> Camos { get; set; } = [];
    public List<CamoCollection> Collections { get; set; } = [];
}