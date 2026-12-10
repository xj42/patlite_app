using Avalonia.Threading;
using Patlite.lib;

namespace Patlite.Avalonia.Services;

public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => Dispatcher.UIThread.Post(action);
}
