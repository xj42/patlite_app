using System.Windows;
using System.Windows.Threading;
using Patlite.lib;

namespace Patlite;

internal sealed class WpfUiDispatcher : IUiDispatcher
{
    public void Post(Action action)
    {
        if (Application.Current?.Dispatcher is { } dispatcher && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(action, DispatcherPriority.DataBind);
        }
        else
        {
            action();
        }
    }
}
