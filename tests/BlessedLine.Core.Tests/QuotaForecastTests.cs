using BlessedLine.Core;
using Xunit;

namespace BlessedLine.Core.Tests;

public sealed class QuotaForecastTests
{
    private static UsagePoint Day(int day, long down, long up) => new(day, -1, "n:", down, up, default);

    [Fact]
    public void ComputesDailyAverageAndRemainingTimeForBothDirections()
    {
        var counter = new Counter { LimitBytes = 1_000_000_000, UsedBytes = 200_000_000 };
        var points = new[]
        {
            Day(20261216, 150_000_000, 50_000_000),
            Day(20261217, 150_000_000, 50_000_000),
            Day(20261218, 0, 0) // zero-traffic day ignored
        };

        var estimate = QuotaForecast.Estimate(counter, points);
        Assert.NotNull(estimate);
        Assert.Equal(200_000_000, estimate.Value.DailyAverageBytes);
        Assert.Equal(TimeSpan.FromDays(4), estimate.Value.RemainingTime);
    }

    [Fact]
    public void RespectsDownloadOnlyAndUploadOnlyDirections()
    {
        var points = new[]
        {
            Day(20261217, 400_000_000, 100_000_000),
            Day(20261218, 400_000_000, 100_000_000)
        };

        var down = new Counter { Direction = TrafficDirection.Download, LimitBytes = 1_200_000_000, UsedBytes = 400_000_000 };
        var downEstimate = QuotaForecast.Estimate(down, points);
        Assert.NotNull(downEstimate);
        Assert.Equal(400_000_000, downEstimate.Value.DailyAverageBytes);
        Assert.Equal(TimeSpan.FromDays(2), downEstimate.Value.RemainingTime);

        var up = new Counter { Direction = TrafficDirection.Upload, LimitBytes = 500_000_000, UsedBytes = 0 };
        var upEstimate = QuotaForecast.Estimate(up, points);
        Assert.NotNull(upEstimate);
        Assert.Equal(100_000_000, upEstimate.Value.DailyAverageBytes);
        Assert.Equal(TimeSpan.FromDays(5), upEstimate.Value.RemainingTime);
    }

    [Fact]
    public void HandlesEmptyHistoryUnlimitedAndExhaustedQuotas()
    {
        var counter = new Counter { LimitBytes = 500_000_000, UsedBytes = 100_000_000 };
        Assert.Null(QuotaForecast.Estimate(counter, []));
        Assert.Null(QuotaForecast.Estimate(counter, [Day(20261218, 0, 0)]));

        var unlimited = new Counter { LimitBytes = null, UsedBytes = 100_000_000 };
        var unlimitedEst = QuotaForecast.Estimate(unlimited, [Day(20261218, 250_000_000, 0)]);
        Assert.NotNull(unlimitedEst);
        Assert.Equal(250_000_000, unlimitedEst.Value.DailyAverageBytes);
        Assert.Null(unlimitedEst.Value.RemainingTime);

        var exhausted = new Counter { LimitBytes = 500_000_000, UsedBytes = 600_000_000 };
        var exhaustedEst = QuotaForecast.Estimate(exhausted, [Day(20261218, 250_000_000, 0)]);
        Assert.NotNull(exhaustedEst);
        Assert.Equal(TimeSpan.Zero, exhaustedEst.Value.RemainingTime);
    }
}
