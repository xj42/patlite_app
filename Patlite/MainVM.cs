using System.Collections.ObjectModel;
using Microsoft.Extensions.Logging;
using Patlite.lib;

namespace Patlite;

public interface IMainVM
{
    ObservableCollection<string> LogLines { get; }
}

public class MainVM(ILogger<MainVM> logger, IPNS pns, TeamsPresenceClient? teamsClient = null)
    : ControllerViewModel(logger, pns, new WpfUiDispatcher(), teamsClient ?? DefaultTeamsClient,
        notifyUnchangedApplied: true), IMainVM
{
    private static readonly TeamsPresenceClient DefaultTeamsClient = new();

    private DateTime _lastAppliedAt;
    public DateTime LastAppliedAt
    {
        get => _lastAppliedAt;
        set => Set(ref _lastAppliedAt, value);
    }
}
