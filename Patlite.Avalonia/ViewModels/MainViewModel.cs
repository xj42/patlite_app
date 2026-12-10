using Microsoft.Extensions.Logging;
using Patlite.lib;

namespace Patlite.Avalonia.ViewModels;

public class MainViewModel(ILogger<MainViewModel> logger, IPNS pns, IUiDispatcher uiDispatcher,
    TeamsPresenceClient teamsClient) : ControllerViewModel(logger, pns, uiDispatcher, teamsClient);
