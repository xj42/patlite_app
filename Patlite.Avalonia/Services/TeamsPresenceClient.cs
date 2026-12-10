using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;

namespace Patlite.Avalonia.Services;

public sealed class TeamsPresenceClient : IDisposable
{
    private static readonly string[] Scopes = ["https://graph.microsoft.com/Presence.Read"];
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };

    internal async Task<Session?> ConnectAsync(TeamsPreferences preferences, bool interactive,
        CancellationToken cancellationToken)
    {
        var app = PublicClientApplicationBuilder.Create(preferences.ClientId.ToString())
            .WithAuthority(AzureCloudInstance.AzurePublic, preferences.TenantId)
            .WithRedirectUri("http://localhost")
            .Build();

        var persistent = await TryRegisterCacheAsync(app);
        cancellationToken.ThrowIfCancellationRequested();
        if (!interactive)
        {
            if (!persistent || preferences.AccountId is null)
            {
                return null;
            }

            var account = await app.GetAccountAsync(preferences.AccountId);
            return account is null ? null : new Session(app, account, persistent);
        }

        var result = await app.AcquireTokenInteractive(Scopes)
            .WithUseEmbeddedWebView(false)
            .WithPrompt(Prompt.SelectAccount)
            .ExecuteAsync(cancellationToken);
        return new Session(app, result.Account, persistent);
    }

    private static async Task<bool> TryRegisterCacheAsync(IPublicClientApplication app)
    {
        const string service = "software.mogura.patlite.teams";
        var storage = new StorageCreationPropertiesBuilder("teams.msalcache", TeamsPreferences.DirectoryPath)
            .WithMacKeyChain(service, "Microsoft Teams")
            .WithLinuxKeyring(service, "default", "Patlite Teams authentication",
                new("Version", "1"), new("Product", "Patlite"))
            .Build();
        try
        {
            var cache = await MsalCacheHelper.CreateAsync(storage);
            cache.VerifyPersistence();
            cache.RegisterCache(app.UserTokenCache);
            return true;
        }
        catch (MsalCachePersistenceException)
        {
            return false;
        }
    }

    internal async Task<TeamsPresence> GetPresenceAsync(Session session, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(session, forceRefresh: false, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return await ReadPresenceAsync(response, cancellationToken);
        }

        using var retry = await SendAsync(session, forceRefresh: true, cancellationToken);
        return await ReadPresenceAsync(retry, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendAsync(Session session, bool forceRefresh, CancellationToken cancellationToken)
    {
        var token = await session.App.AcquireTokenSilent(Scopes, session.Account)
            .WithForceRefresh(forceRefresh)
            .ExecuteAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me/presence");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        return await _http.SendAsync(request, cancellationToken);
    }

    private static async Task<TeamsPresence> ReadPresenceAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retry = response.Headers.RetryAfter;
            var delay = retry?.Delta ?? (retry?.Date - DateTimeOffset.UtcNow) ?? TimeSpan.FromMinutes(1);
            throw new TeamsThrottledException(delay);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TeamsPresence>(cancellationToken)
            ?? throw new JsonException("Microsoft Graph returned an empty presence response.");
    }

    public void Dispose() => _http.Dispose();

    internal sealed record Session(IPublicClientApplication App, IAccount Account, bool IsPersistent);
}

internal sealed class TeamsThrottledException(TimeSpan retryAfter) : Exception
{
    public TimeSpan RetryAfter { get; } = retryAfter;
}
