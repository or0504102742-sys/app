using System.Text.Json;
using GalaxyBudsStudio.Models;

namespace GalaxyBudsStudio.Services;

public static class ProfileStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GalaxyBudsStudioOriginal");

    private static readonly string FilePath = Path.Combine(Folder, "eq-profiles.json");

    public static List<EqProfile> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return Defaults();
            var profiles = JsonSerializer.Deserialize<List<EqProfile>>(File.ReadAllText(FilePath));
            return profiles?.Where(p => p.Bands is { Length: 9 }).ToList() ?? Defaults();
        }
        catch
        {
            return Defaults();
        }
    }

    public static void SaveAll(IEnumerable<EqProfile> profiles)
    {
        Directory.CreateDirectory(Folder);
        var json = JsonSerializer.Serialize(profiles, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath, json);
    }

    private static List<EqProfile> Defaults() =>
    [
        new EqProfile { Name = "מאוזן", Bands = [0, 0, 0, 0, 0, 0, 0, 0, 0] },
        new EqProfile { Name = "בס מודגש", Bands = [5, 4, 3, 1, 0, 0, 1, 2, 2] },
        new EqProfile { Name = "דיבור ופודקאסט", Bands = [-2, -1, 0, 2, 3, 3, 2, 1, 0] },
        new EqProfile { Name = "חד ובהיר", Bands = [-1, 0, 1, 1, 0, 2, 3, 4, 4] }
    ];
}
