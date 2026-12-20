using BlessedLine.Core;

namespace BlessedLine.Desktop;

/// <summary>Tells the user, once per period, that a monthly quota will not last until it renews.</summary>
internal static class EarlyQuotaWarning
{
    /// <summary>Returns the message shown for this counter, or null when there was nothing to say.</summary>
    internal static string? Check(Counter counter, WindowStateData settings, TrayMenu tray)
    {
        if (!settings.ForecastWarnings || QuotaForecast.TakeEarlyWarning(counter, DateTimeOffset.Now) is not { } runOut) return null;
        var message = TextCatalog.Format("ForecastWarning", counter.Name,
            runOut.RunsOut.ToString("m", TextCatalog.Culture), runOut.Renews.ToString("m", TextCatalog.Culture));
        tray.Notify(message);
        return message;
    }
}
