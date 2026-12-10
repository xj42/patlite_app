using Patlite.lib;

namespace Patlite.Avalonia.Services;

internal sealed record TeamsPresence(string? Availability, string? Activity)
{
    public (string Label, La6Colour? Colour) Status =>
        (Availability?.ToUpperInvariant(), Activity?.ToUpperInvariant()) switch
        {
            ("AVAILABLE", "OUTOFOFFICE") or ("OUTOFOFFICE", _) => ("Out of office", La6Colour.Off),
            ("AVAILABLE", _) => ("Available", La6Colour.Green),
            ("AWAY" or "AVAILABLEIDLE", _) => ("Away", La6Colour.Amber),
            ("BERIGHTBACK", _) => ("Be right back", La6Colour.Amber),
            ("BUSY" or "BUSYIDLE", "INACALL" or "INACONFERENCECALL") or
                ("INACALL" or "INACONFERENCECALL", _) => ("In a call", La6Colour.Red),
            ("BUSY" or "BUSYIDLE", "INAMEETING") or ("INAMEETING", _) => ("In a meeting", La6Colour.Red),
            ("BUSY" or "BUSYIDLE", _) => ("Busy", La6Colour.Red),
            ("DONOTDISTURB", "PRESENTING") or ("PRESENTING", _) => ("Presenting", La6Colour.Purple),
            ("DONOTDISTURB", "FOCUSING") or ("FOCUSING", _) => ("Focusing", La6Colour.Purple),
            ("DONOTDISTURB", _) => ("Do not disturb", La6Colour.Purple),
            ("OFFLINE" or "OFFWORK", _) => ("Offline", La6Colour.Off),
            _ => ("Presence unknown", null)
        };
}
