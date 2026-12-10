namespace Patlite.lib;

public interface IUiDispatcher
{
    void Post(Action action);
}
