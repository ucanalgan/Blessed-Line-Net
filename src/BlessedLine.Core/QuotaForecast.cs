using System.Globalization;

namespace BlessedLine.Core;

public readonly record struct QuotaEstimate(long DailyAverageBytes, TimeSpan? RemainingTime);

/// <summary>Local dates on which a quota is expected to run out and to renew.</summary>
public readonly record struct QuotaRunOut(DateTime RunsOut, DateTime Renews);

public static class QuotaForecast
{
    private const double MaximumDays = 3650;
    private const int MinimumDays = 3;
    private const int MinimumShare = 5;

    /// <summary>
    /// When the pace of the current monthly period uses up the quota at least a day before it renews.
    /// Null for other counters, in the first three days, below a fifth of the quota, and once the closer
    /// quota warning was given.
    /// </summary>
    public static QuotaRunOut? RunsOutEarly(Counter counter, DateTimeOffset now)
    {
        if (counter is not { Period: QuotaPeriod.Monthly, State: CounterState.Running, WarningDelivered: false, LimitDelivered: false } ||
            counter.LimitBytes is not > 0 || counter.UsedBytes <= 0 || counter.UsedBytes >= counter.LimitBytes ||
            counter.UsedBytes < (double)counter.LimitBytes / MinimumShare ||
            !DateTime.TryParseExact(counter.PeriodKey, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)) return null;

        var elapsed = now.DateTime - start;
        if (elapsed < TimeSpan.FromDays(MinimumDays)) return null;
        var month = new DateTime(start.Year, start.Month, 1).AddMonths(1);
        var renews = month.AddDays(Math.Min(Math.Clamp(counter.ResetDay, 1, 31), DateTime.DaysInMonth(month.Year, month.Month)) - 1);
        var runsOut = start + elapsed * ((double)counter.LimitBytes / counter.UsedBytes);
        return runsOut <= renews.AddDays(-1) ? new(runsOut, renews) : null;
    }

    /// <summary>The same answer, given once per period.</summary>
    public static QuotaRunOut? TakeEarlyWarning(Counter counter, DateTimeOffset now)
    {
        if (counter.ForecastPeriod is not null && counter.ForecastPeriod == counter.PeriodKey) return null;
        if (RunsOutEarly(counter, now) is not { } runOut) return null;
        counter.ForecastPeriod = counter.PeriodKey;
        return runOut;
    }

    public static QuotaEstimate? Estimate(Counter? counter, IReadOnlyList<UsagePoint> dailyPoints)
    {
        if (dailyPoints.Count == 0) return null;

        var direction = counter?.Direction ?? TrafficDirection.Both;
        long totalBytes = 0;
        var activeDays = 0;
        foreach (var point in dailyPoints)
        {
            var bytes = direction switch
            {
                TrafficDirection.Download => point.Download,
                TrafficDirection.Upload => point.Upload,
                _ => point.Download + point.Upload
            };
            if (bytes <= 0) continue;
            totalBytes += bytes;
            activeDays++;
        }

        if (activeDays == 0 || totalBytes <= 0) return null;

        var dailyAverage = totalBytes / activeDays;
        if (dailyAverage <= 0) return null;

        TimeSpan? remainingTime = null;
        if (counter is { LimitBytes: long limit } && limit > 0)
        {
            var remainingBytes = Math.Max(0, limit - counter.UsedBytes);
            if (remainingBytes == 0)
            {
                remainingTime = TimeSpan.Zero;
            }
            else
            {
                var days = Math.Min(MaximumDays, (double)remainingBytes / dailyAverage);
                remainingTime = TimeSpan.FromDays(days);
            }
        }

        return new QuotaEstimate(dailyAverage, remainingTime);
    }
}
