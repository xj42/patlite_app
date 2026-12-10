using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace Patlite.lib;

public sealed class UiLogSink : ILogEventSink
{
    private readonly ControllerViewModel _vm;
    private readonly MessageTemplateTextFormatter _formatter;

    public UiLogSink(ControllerViewModel vm, string? template = null)
    {
        _vm = vm;
        _formatter = new MessageTemplateTextFormatter(
            template ?? "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}");
    }

    public void Emit(LogEvent logEvent)
    {
        using var sw = new StringWriter();
        _formatter.Format(logEvent, sw);
        _vm.AddUiLogLine(sw.ToString().TrimEnd());
    }
}
