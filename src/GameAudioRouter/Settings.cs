using System.Text.Json;

namespace GameAudioRouter;

class KnownGame
{
    public string Name { get; set; } = "";
    public DateTime FirstSeen { get; set; }
    /// <summary>True if this tool routed it; false if it was already installed or the user had already picked an output.</summary>
    public bool Routed { get; set; }
}

class Settings
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GameAudioRouter");
    static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public string? TargetDeviceId { get; set; }
    public bool Paused { get; set; }
    /// <summary>Key: lower-case game folder path.</summary>
    public Dictionary<string, KnownGame> Games { get; set; } = new();

    public static Settings Load()
    {
        if (File.Exists(FilePath))
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();

        // First run ever: everything already installed counts as "already set up".
        var s = new Settings();
        foreach (string folder in Steam.InstalledGameFolders())
            s.Games.TryAdd(folder.ToLowerInvariant(), new KnownGame { Name = Path.GetFileName(folder), FirstSeen = DateTime.Now });
        s.Save();
        return s;
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
