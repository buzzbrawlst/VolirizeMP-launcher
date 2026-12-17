namespace VolirizeMP.Launcher.Models;

public sealed class LocalBuild
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Fortnite OG";
    public string Season { get; set; } = "Custom";
    public string Version { get; set; } = "";
    public string InstallPath { get; set; } = "";
    public string LaunchArguments { get; set; } = "";
    public bool IsFavourite { get; set; }
    public DateTime? LastPlayedUtc { get; set; }
    public string VerificationStatus { get; set; } = "Not verified";
    public DateTime AddedUtc { get; set; } = DateTime.UtcNow;
    public string DisplayVersion => string.IsNullOrWhiteSpace(Version) ? Season : $"{Season} · {Version}";
    public string LastPlayedLabel => LastPlayedUtc is null ? "Never played" : $"Last played {LastPlayedUtc.Value.ToLocalTime():g}";
    public string FavouriteLabel => IsFavourite ? "★ FAVOURITE" : "";
}