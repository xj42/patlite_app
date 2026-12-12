using Microsoft.Extensions.Logging.Abstractions;
using Patlite.lib;

namespace Patlite.Tests;

public class TeamsSettingsTests
{
    [Fact]
    public async Task RegistrationIdsAreRestoredWithoutSigningIn()
    {
        var directory = Directory.CreateTempSubdirectory("patlite-teams-");
        try
        {
            var path = Path.Combine(directory.FullName, "teams.json");
            using var client = new TeamsPresenceClient();
            var pns = new PNS(NullLogger<PNS>.Instance, new PatliteCommandBuilder());
            var controller = new ControllerViewModel(NullLogger.Instance, pns, new ImmediateDispatcher(), client);
            var appId = Guid.NewGuid().ToString();
            var tenantId = Guid.NewGuid().ToString();

            var settings = new TeamsViewModel(controller, client, path);
            await settings.RestoreAsync();
            controller.Ip = "192.0.2.50";
            controller.Port = "10000";
            Assert.Equal("10000", TeamsPreferences.Load(path)!.Port);
            settings.ClientId = appId;
            settings.Stop();
            var reopened = new TeamsViewModel(controller, client, path);
            await reopened.RestoreAsync();
            Assert.Equal(appId, reopened.ClientId);
            Assert.Equal("", reopened.TenantId);

            Assert.Equal("192.0.2.50", TeamsPreferences.Load(path)!.Ip);
            Assert.Equal("10000", TeamsPreferences.Load(path)!.Port);
            reopened.TenantId = tenantId;
            reopened.ClientId = "partial edit";
            reopened.Stop();
            var freshController = new ControllerViewModel(NullLogger.Instance, pns, new ImmediateDispatcher(), client);
            var restarted = new TeamsViewModel(freshController, client, path);
            await restarted.RestoreAsync();
            Assert.Equal(appId, restarted.ClientId);
            Assert.Equal(tenantId, restarted.TenantId);
            Assert.Equal("192.0.2.50", freshController.Ip);
            Assert.Equal("10000", freshController.Port);
            Assert.False(restarted.IsActive);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class ImmediateDispatcher : IUiDispatcher
    {
        public void Post(Action action) => action();
    }
}
