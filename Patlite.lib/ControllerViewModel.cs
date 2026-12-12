using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Extensions.Logging;

namespace Patlite.lib;

public class ControllerViewModel : ViewModelBase
{
    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private CancellationTokenSource? _pendingPreset;
    private readonly ILogger _logger;
    private readonly IPNS _pns;
    private readonly IUiDispatcher _uiDispatcher;
    private readonly bool _notifyUnchangedApplied;

    public ControllerViewModel(ILogger logger, IPNS pns, IUiDispatcher uiDispatcher,
        TeamsPresenceClient teamsClient, bool notifyUnchangedApplied = false)
    {
        _logger = logger;
        _pns = pns;
        _uiDispatcher = uiDispatcher;
        _notifyUnchangedApplied = notifyUnchangedApplied;
        Teams = new TeamsViewModel(this, teamsClient);

        La6Colours = Enum.GetValues<La6Colour>();
        FlashValues = Enum.GetValues<Flash>();
        BuzzerValues = Enum.GetValues<BuzzerPattern>();

        _tier1 = La6Colour.Red;
        _tier2 = _tier3 = _tier4 = _tier5 = La6Colour.Off;
        _flash = Flash.Off;
        _buzzer = BuzzerPattern.Off;

        _appliedTier1 = _appliedTier2 = _appliedTier3 = _appliedTier4 = _appliedTier5 = La6Colour.Off;
        _appliedFlash = Flash.Off;
        _appliedBuzzer = BuzzerPattern.Off;

        SendCommand = new AsyncRelayCommand(SendAsync, _ => (!IsBusy || _pendingPreset != null) && IsEndpointValid());
        OffCommand = new AsyncRelayCommand(OffAsync, _ => (!IsBusy || _pendingPreset != null) && IsEndpointValid());
        ApplyAndSendPresetCommand = new AsyncRelayCommand(ApplyAndSendPresetAsync, _ => (!IsBusy || _pendingPreset != null) && IsEndpointValid());

        Presets.Add(LightPreset.From("Free", La6Colour.Green, La6Colour.Off, La6Colour.Off, La6Colour.Off, La6Colour.Off, Flash.Off, BuzzerPattern.Off));
        Presets.Add(LightPreset.From("Concentrating", La6Colour.Amber, La6Colour.Amber, La6Colour.Amber, La6Colour.White, La6Colour.White, Flash.Off, BuzzerPattern.Off));
        Presets.Add(LightPreset.From("Busy", La6Colour.Red, La6Colour.Red, La6Colour.Red, La6Colour.White, La6Colour.White, Flash.Off, BuzzerPattern.Off));
        Presets.Add(LightPreset.From("Normal", La6Colour.Green, La6Colour.Purple, La6Colour.Blue, La6Colour.Pink, La6Colour.Lemon, Flash.Off, BuzzerPattern.Off));
        Presets.Add(LightPreset.From("Fire", La6Colour.Red, La6Colour.Red, La6Colour.Red, La6Colour.Red, La6Colour.Red, Flash.On, BuzzerPattern.Off));
    }

    public ObservableCollection<LightPreset> Presets { get; } = new();
    public ObservableCollection<string> LogLines { get; } = new();
    public ICommand SendCommand { get; }
    public ICommand OffCommand { get; }
    public ICommand ApplyAndSendPresetCommand { get; }
    public TeamsViewModel Teams { get; }

    public IReadOnlyList<La6Colour> La6Colours { get; }
    public IReadOnlyList<Flash> FlashValues { get; }
    public IReadOnlyList<BuzzerPattern> BuzzerValues { get; }

    private string _ip = string.Empty;
    public string Ip
    {
        get => _ip;
        set
        {
            if (Set(ref _ip, value))
            {
                CancelPendingPreset();
                RaiseCanExecuteChanged();
            }
        }
    }

    private string _port = string.Empty;
    public string Port
    {
        get => _port;
        set
        {
            if (Set(ref _port, value))
            {
                CancelPendingPreset();
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _tier1;
    public La6Colour Tier1
    {
        get => _tier1;
        set
        {
            if (Set(ref _tier1, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _tier2;
    public La6Colour Tier2
    {
        get => _tier2;
        set
        {
            if (Set(ref _tier2, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _tier3;
    public La6Colour Tier3
    {
        get => _tier3;
        set
        {
            if (Set(ref _tier3, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _tier4;
    public La6Colour Tier4
    {
        get => _tier4;
        set
        {
            if (Set(ref _tier4, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _tier5;
    public La6Colour Tier5
    {
        get => _tier5;
        set
        {
            if (Set(ref _tier5, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private Flash _flash;
    public Flash Flash
    {
        get => _flash;
        set
        {
            if (Set(ref _flash, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private BuzzerPattern _buzzer;
    public BuzzerPattern Buzzer
    {
        get => _buzzer;
        set
        {
            if (Set(ref _buzzer, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private La6Colour _appliedTier1;
    public La6Colour AppliedTier1
    {
        get => _appliedTier1;
        private set => Set(ref _appliedTier1, value, _notifyUnchangedApplied);
    }

    private La6Colour _appliedTier2;
    public La6Colour AppliedTier2
    {
        get => _appliedTier2;
        private set => Set(ref _appliedTier2, value, _notifyUnchangedApplied);
    }

    private La6Colour _appliedTier3;
    public La6Colour AppliedTier3
    {
        get => _appliedTier3;
        private set => Set(ref _appliedTier3, value, _notifyUnchangedApplied);
    }

    private La6Colour _appliedTier4;
    public La6Colour AppliedTier4
    {
        get => _appliedTier4;
        private set => Set(ref _appliedTier4, value, _notifyUnchangedApplied);
    }

    private La6Colour _appliedTier5;
    public La6Colour AppliedTier5
    {
        get => _appliedTier5;
        private set => Set(ref _appliedTier5, value, _notifyUnchangedApplied);
    }

    private Flash _appliedFlash;
    public Flash AppliedFlash
    {
        get => _appliedFlash;
        private set => Set(ref _appliedFlash, value, _notifyUnchangedApplied);
    }

    private BuzzerPattern _appliedBuzzer;
    public BuzzerPattern AppliedBuzzer
    {
        get => _appliedBuzzer;
        private set => Set(ref _appliedBuzzer, value, _notifyUnchangedApplied);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (Set(ref _isBusy, value))
            {
                RaiseCanExecuteChanged();
            }
        }
    }

    private bool TryParsePort(out int port)
        => int.TryParse(Port, out port) && port is >= 1 and <= 65535;

    private bool IsEndpointValid() => GetEndpoint().HasValue;

    internal PatliteConfig? GetEndpoint() => !string.IsNullOrWhiteSpace(Ip) && TryParsePort(out var port)
        ? new PatliteConfig { ip = Ip.Trim(), port = port }
        : null;

    private async Task SendAsync(object? _)
    {
        CancelPendingPreset();
        await TransmitAsync(GetEndpoint(), new PatlitePattern
        {
            Tier1 = Tier1,
            Tier2 = Tier2,
            Tier3 = Tier3,
            Tier4 = Tier4,
            Tier5 = Tier5,
            Flash = Flash,
            Buzzer = Buzzer
        }, "Pattern");
    }

    private async Task OffAsync(object? _)
    {
        CancelPendingPreset();
        await TransmitAsync(GetEndpoint(), new PatlitePattern(), "Off");
    }

    private async Task ApplyAndSendPresetAsync(object? parameter)
    {
        if (parameter is not LightPreset preset)
        {
            return;
        }

        CancelPendingPreset();
        using var pending = new CancellationTokenSource();
        _pendingPreset = pending;
        var endpoint = GetEndpoint();
        var pattern = new PatlitePattern
        {
            Tier1 = preset.Tier1,
            Tier2 = preset.Tier2,
            Tier3 = preset.Tier3,
            Tier4 = preset.Tier4,
            Tier5 = preset.Tier5,
            Flash = preset.Flash,
            Buzzer = preset.Buzzer
        };
        try
        {
            while (await TransmitAsync(endpoint, pattern, $"Preset '{preset.Name}'", pending.Token)
                   == UdpSendResult.HostUnavailable)
            {
                _logger.LogInformation("Retrying preset '{Name}' in two seconds.", preset.Name);
                await Task.Delay(TimeSpan.FromSeconds(2), pending.Token);
            }
        }
        catch (OperationCanceledException) when (pending.IsCancellationRequested)
        {
            // A newer command, endpoint edit, or window close superseded this preset.
        }
        finally
        {
            if (ReferenceEquals(_pendingPreset, pending))
                _pendingPreset = null;
        }
    }

    private void CancelPendingPreset()
    {
        var pending = _pendingPreset;
        _pendingPreset = null;
        pending?.Cancel();
    }

    public void Stop()
    {
        CancelPendingPreset();
        Teams.Stop();
    }

    internal async Task<bool> SendTeamsAsync(PatliteConfig endpoint, string status, La6Colour colour,
        CancellationToken cancellationToken)
    {
        if (IsBusy || cancellationToken.IsCancellationRequested)
            return false;

        CancelPendingPreset();
        return await TransmitAsync(endpoint, new PatlitePattern { Tier1 = colour }, $"Teams {status}",
            cancellationToken) == UdpSendResult.Sent;
    }

    private async Task<UdpSendResult> TransmitAsync(PatliteConfig? endpoint, PatlitePattern pattern, string description,
        CancellationToken cancellationToken = default)
    {
        if (endpoint is not { } cfg || cancellationToken.IsCancellationRequested)
            return UdpSendResult.Failed;

        await _sendGate.WaitAsync(cancellationToken);
        IsBusy = true;
        try
        {
            var result = await _pns.SendWithResultAsync(cfg, pattern, cancellationToken);
            if (result == UdpSendResult.Sent)
            {
                _logger.LogInformation("{Description} sent.", description);
                ApplyPatternToApplied(pattern);
            }
            else if (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Failed to send {Description}.", description);
            }
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return UdpSendResult.Failed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending {Description}.", description);
            return UdpSendResult.Failed;
        }
        finally
        {
            IsBusy = false;
            _sendGate.Release();
        }
    }

    private void RaiseCanExecuteChanged()
    {
        (SendCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (OffCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ApplyAndSendPresetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    internal void AddUiLogLine(string line)
    {
        _uiDispatcher.Post(() =>
        {
            LogLines.Add(line);
            if (LogLines.Count > 200)
            {
                LogLines.RemoveAt(0);
            }
        });
    }

    private void ApplyPatternToApplied(PatlitePattern pattern)
    {
        _uiDispatcher.Post(() =>
        {
            AppliedTier1 = pattern.Tier1;
            AppliedTier2 = pattern.Tier2;
            AppliedTier3 = pattern.Tier3;
            AppliedTier4 = pattern.Tier4;
            AppliedTier5 = pattern.Tier5;
            AppliedFlash = pattern.Flash;
            AppliedBuzzer = pattern.Buzzer;
        });
    }
}
