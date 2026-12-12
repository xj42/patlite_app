using System.ComponentModel;
using System.Net;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Identity.Client;

namespace Patlite.lib;

public sealed class TeamsViewModel : ViewModelBase
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(15);
    private readonly ControllerViewModel _controller;
    private readonly TeamsPresenceClient _client;
    private readonly string _preferencesPath;
    private readonly AsyncRelayCommand _connectCommand;
    private readonly AsyncRelayCommand _stopCommand;
    private CancellationTokenSource? _activity;
    private TeamsPreferences? _savedPreferences;
    private bool _disconnectRequested;
    private bool _closed;

    internal TeamsViewModel(ControllerViewModel controller, TeamsPresenceClient client, string? preferencesPath = null)
    {
        _controller = controller;
        _client = client;
        _preferencesPath = preferencesPath ?? TeamsPreferences.DefaultPath;
        _connectCommand = new AsyncRelayCommand(_ => SignInAsync(), _ => !IsActive && !_closed);
        _stopCommand = new AsyncRelayCommand(_ =>
        {
            _disconnectRequested = true;
            _activity?.Cancel();
            return Task.CompletedTask;
        }, _ => IsActive && !_closed);
    }

    public ICommand ConnectCommand => _connectCommand;
    public ICommand StopCommand => _stopCommand;

    private string _clientId = "";
    public string ClientId
    {
        get => _clientId;
        set
        {
            if (Set(ref _clientId, value))
            {
                SaveRegistration();
            }
        }
    }

    private string _tenantId = "";
    public string TenantId
    {
        get => _tenantId;
        set
        {
            if (Set(ref _tenantId, value))
            {
                SaveRegistration();
            }
        }
    }

    private string _status = "Not connected";
    public string Status { get => _status; private set => Set(ref _status, value); }

    private string? _storageMessage;
    public string? StorageMessage { get => _storageMessage; private set => Set(ref _storageMessage, value); }

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        private set
        {
            if (Set(ref _isActive, value))
            {
                _connectCommand.RaiseCanExecuteChanged();
                _stopCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _stopLabel = "Cancel";
    public string StopLabel { get => _stopLabel; private set => Set(ref _stopLabel, value); }

    public async Task RestoreAsync()
    {
        TeamsPreferences? preferences;
        try
        {
            preferences = TeamsPreferences.Load(_preferencesPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            StorageMessage = "Could not load saved Teams settings.";
            return;
        }

        _controller.PropertyChanged -= OnControllerSettingChanged;
        if (preferences is not null)
        {
            _savedPreferences = preferences;
            Set(ref _clientId, preferences.ClientId == Guid.Empty ? "" : preferences.ClientId.ToString(), name: nameof(ClientId));
            Set(ref _tenantId, preferences.TenantId == Guid.Empty ? "" : preferences.TenantId.ToString(), name: nameof(TenantId));
            _controller.Ip = preferences.Ip;
            _controller.Port = preferences.Port;
        }
        _controller.PropertyChanged += OnControllerSettingChanged;

        if (preferences?.AccountId is not null && preferences.ClientId != Guid.Empty && preferences.TenantId != Guid.Empty)
        {
            await ConnectAsync(preferences, interactive: false);
        }
    }

    public void Stop()
    {
        _controller.PropertyChanged -= OnControllerSettingChanged;
        _closed = true;
        _activity?.Cancel();
    }

    private void OnControllerSettingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ControllerViewModel.Ip) or nameof(ControllerViewModel.Port))
            Save(_savedPreferences ?? new TeamsPreferences(Guid.Empty, Guid.Empty));
    }

    private void SaveRegistration()
    {
        if (IsActive || _closed)
        {
            return;
        }

        var previous = _savedPreferences ?? new TeamsPreferences(Guid.Empty, Guid.Empty,
            Ip: _controller.Ip, Port: _controller.Port);
        var clientId = RememberedId(ClientId, previous.ClientId);
        var tenantId = RememberedId(TenantId, previous.TenantId);
        if (clientId != previous.ClientId || tenantId != previous.TenantId)
        {
            Save(previous with { ClientId = clientId, TenantId = tenantId, AccountId = null });
        }
    }

    private static Guid RememberedId(string input, Guid previous)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Guid.Empty;
        }

        return Guid.TryParse(input, out var id) && id != Guid.Empty ? id : previous;
    }

    private async Task SignInAsync()
    {
        if (!Guid.TryParse(ClientId, out var clientId) || clientId == Guid.Empty ||
            !Guid.TryParse(TenantId, out var tenantId) || tenantId == Guid.Empty)
        {
            Status = "Enter valid Entra application and directory IDs.";
            return;
        }

        var preferences = new TeamsPreferences(clientId, tenantId, Ip: _controller.Ip, Port: _controller.Port);
        await ConnectAsync(preferences, interactive: true);
    }

    private async Task ConnectAsync(TeamsPreferences preferences, bool interactive)
    {
        if (IsActive || _closed)
        {
            return;
        }

        using var activity = new CancellationTokenSource();
        _activity = activity;
        _disconnectRequested = false;
        IsActive = true;
        StopLabel = "Cancel";
        StorageMessage = null;
        if (interactive)
        {
            Save(preferences);
        }
        Status = interactive ? "Sign in using your browser…" : "Restoring Teams connection…";
        TeamsPresenceClient.Session? session = null;
        try
        {
            using (var signIn = CancellationTokenSource.CreateLinkedTokenSource(activity.Token))
            {
                signIn.CancelAfter(TimeSpan.FromMinutes(5));
                session = await _client.ConnectAsync(preferences, interactive, signIn.Token);
            }

            activity.Token.ThrowIfCancellationRequested();
            if (session is null)
            {
                Status = "Sign in again to resume Teams sync.";
                Save(preferences with { AccountId = null });
                return;
            }

            if (!session.IsPersistent)
            {
                StorageMessage ??= "Secure storage is unavailable. Sign in again after restarting Patlite.";
            }
            StopLabel = "Disconnect";
            Status = "Checking Teams presence…";
            await FollowAsync(session, preferences, activity.Token);
        }
        catch (OperationCanceledException)
        {
            Status = activity.IsCancellationRequested ? "Not connected" : "Microsoft sign-in timed out.";
        }
        catch (MsalUiRequiredException)
        {
            Status = "Sign in again to resume Teams sync.";
            _disconnectRequested = true;
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
        {
            Status = ex.StatusCode == HttpStatusCode.Forbidden
                ? "Teams access denied. Check consent for Presence.Read."
                : "Sign in again to resume Teams sync.";
            _disconnectRequested = true;
        }
        catch (MsalException ex)
        {
            Status = $"Microsoft sign-in failed ({ex.ErrorCode}).";
        }
        catch (Exception)
        {
            Status = "Could not connect to Microsoft Teams.";
        }
        finally
        {
            if (_disconnectRequested)
            {
                Save(preferences with { AccountId = null, Ip = _controller.Ip, Port = _controller.Port });
                if (session is not null)
                {
                    try
                    {
                        await session.App.RemoveAsync(session.Account);
                    }
                    catch (Exception)
                    {
                        StorageMessage = "Could not clear the Microsoft sign-in cache.";
                    }
                }
            }
            _activity = null;
            IsActive = false;
        }
    }

    private async Task FollowAsync(TeamsPresenceClient.Session session, TeamsPreferences preferences,
        CancellationToken cancellationToken)
    {
        (string Status, PatliteConfig Endpoint)? lastSent = null;
        while (true)
        {
            var delay = PollInterval;
            try
            {
                var presence = await _client.GetPresenceAsync(session, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                var (label, colour) = presence.Status;
                var endpoint = _controller.GetEndpoint();
                var next = preferences with
                {
                    AccountId = session.IsPersistent ? session.Account.HomeAccountId.Identifier : null
                };
                Save(next);

                Status = endpoint is null ? $"{label} · Set IP and port" : label;
                if (colour is null)
                {
                    lastSent = null;
                }
                else if (endpoint is { } target && lastSent?.Equals((label, target)) != true &&
                    await _controller.SendTeamsAsync(target, label, colour.Value, cancellationToken))
                {
                    lastSent = (label, target);
                }
            }
            catch (TeamsThrottledException ex)
            {
                delay = ex.RetryAfter > delay ? ex.RetryAfter : delay;
                Status = "Teams rate limit. Retrying…";
            }
            catch (HttpRequestException ex) when (ex.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized))
            {
                Status = "Teams sync interrupted. Retrying…";
            }
            catch (Exception ex) when ((ex is JsonException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                Status = "Teams sync interrupted. Retrying…";
            }
            catch (MsalServiceException ex) when (ex is not MsalUiRequiredException &&
                (ex.StatusCode is 408 or 429 || ex.StatusCode >= 500))
            {
                Status = "Microsoft sign-in interrupted. Retrying…";
            }

            await Task.Delay(delay, cancellationToken);
        }
    }

    private void Save(TeamsPreferences preferences)
    {
        preferences = preferences with { Ip = _controller.Ip, Port = _controller.Port };
        if (preferences == _savedPreferences)
        {
            return;
        }

        try
        {
            preferences.Save(_preferencesPath);
            _savedPreferences = preferences;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StorageMessage = "Could not save settings.";
        }
    }
}
