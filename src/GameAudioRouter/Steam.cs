using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace GameAudioRouter;

static class Steam
{
    const string Marker = @"\steamapps\common\";

    /// <summary>Returns the game's folder (e.g. G:\SteamLibrary\steamapps\common\Foo) if the exe is a Steam game.</summary>
    public static string? GameFolder(string exePath)
    {
        int i = exePath.IndexOf(Marker, StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        int end = exePath.IndexOf('\\', i + Marker.Length);
        return end < 0 ? null : exePath[..end];
    }

    /// <summary>All game folders currently installed in every Steam library.</summary>
    public static IEnumerable<string> InstalledGameFolders()
    {
        if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is not string steam)
            yield break;

        string vdf = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(vdf)) yield break;

        foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"(.+?)\""))
        {
            string common = Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), "steamapps", "common");
            if (!Directory.Exists(common)) continue;
            foreach (string dir in Directory.GetDirectories(common))
                yield return dir;
        }
    }
}
