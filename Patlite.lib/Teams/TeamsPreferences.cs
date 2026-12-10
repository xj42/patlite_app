using System.Text.Json;

namespace Patlite.lib;

internal sealed record TeamsPreferences(Guid ClientId, Guid TenantId, string? AccountId = null,
    string Ip = "", string Port = "")
{
    internal static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Patlite");
    internal static readonly string DefaultPath = Path.Combine(DirectoryPath, "teams.json");

    public static TeamsPreferences? Load(string path) => File.Exists(path)
        ? JsonSerializer.Deserialize<TeamsPreferences>(File.ReadAllText(path))
        : null;

    public void Save(string path)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $"teams-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(this));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
