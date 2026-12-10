using System.Text.Json;

namespace Patlite.Avalonia.Services;

internal sealed record TeamsPreferences(Guid ClientId, Guid TenantId, string? AccountId = null,
    string Ip = "", string Port = "")
{
    internal static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Patlite");
    private static readonly string PreferencesPath = Path.Combine(DirectoryPath, "teams.json");

    public static TeamsPreferences? Load() => File.Exists(PreferencesPath)
        ? JsonSerializer.Deserialize<TeamsPreferences>(File.ReadAllText(PreferencesPath))
        : null;

    public void Save()
    {
        Directory.CreateDirectory(DirectoryPath);
        var temporaryPath = Path.Combine(DirectoryPath, $"teams-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this));
            File.Move(temporaryPath, PreferencesPath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
