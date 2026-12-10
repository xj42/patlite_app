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

            var settings = new TeamsViewModel(controller, client, path) { ClientId = appId };
            var reopened = new TeamsViewModel(controller, client, path);
            await reopened.RestoreAsync();
            Assert.Equal(appId, reopened.ClientId);
            Assert.Equal("", reopened.TenantId);

            reopened.TenantId = tenantId;
            reopened.ClientId = "partial edit";
            var restarted = new TeamsViewModel(controller, client, path);
            await restarted.RestoreAsync();
            Assert.Equal(appId, restarted.ClientId);
            Assert.Equal(tenantId, restarted.TenantId);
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
