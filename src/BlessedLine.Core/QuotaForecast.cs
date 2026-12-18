namespace BlessedLine.Core;

public readonly record struct QuotaEstimate(long DailyAverageBytes, TimeSpan? RemainingTime);

public static class QuotaForecast
{
    private const double MaximumDays = 3650;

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
