using System.IO;
using System.Text.Json;
using VolirizeMP.Launcher.Models;

namespace VolirizeMP.Launcher.Services;

public sealed class BuildLibraryService
{
    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VolirizeMP");
    private static readonly string FilePath = Path.Combine(Folder, "builds.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public List<LocalBuild> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return [];
            return JsonSerializer.Deserialize<List<LocalBuild>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch { return []; }
    }

    public void Save(IEnumerable<LocalBuild> builds)
    {
        Directory.CreateDirectory(Folder);
        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(builds, JsonOptions));
        File.Move(tempPath, FilePath, true);
    }

    public static string FindFortniteExecutable(string installPath)
    {
        var relative = Path.Combine("FortniteGame", "Binaries", "Win64");
        var candidates = new[]
        {
            Path.Combine(installPath, relative, "FortniteClient-Win64-Shipping.exe"),
            Path.Combine(installPath, relative, "FortniteClient-Win64-Shipping_EAC.exe"),
            Path.Combine(installPath, relative, "FortniteClient-Win64-Shipping_BE.exe")
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }

    public static (bool IsValid, string Message) Verify(LocalBuild build)
    {
        if (string.IsNullOrWhiteSpace(build.InstallPath) || !Directory.Exists(build.InstallPath))
            return (false, "Install folder not found.");
        if (!File.Exists(FindFortniteExecutable(build.InstallPath)))
            return (false, "Fortnite shipping executable is missing.");
        var paks = Path.Combine(build.InstallPath, "FortniteGame", "Content", "Paks");
        if (!Directory.Exists(paks))
            return (false, "Fortnite Content/Paks folder is missing.");
        if (!Directory.EnumerateFiles(paks, "*.pak", SearchOption.TopDirectoryOnly).Any())
            return (false, "No .pak content files were found.");
        return (true, "Core files found. Full file integrity has not been checked.");
    }
}