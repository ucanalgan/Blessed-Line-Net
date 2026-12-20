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

public sealed class EarlyQuotaWarningTests
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(3);
    private static DateTimeOffset At(int month, int day, int hour = 0) => new(2026, month, day, hour, 0, 0, Offset);
    private static Counter Monthly(long used, int resetDay = 1, string key = "2026-12-01") => new()
    {
        Period = QuotaPeriod.Monthly, ResetDay = resetDay, PeriodKey = key, LimitBytes = 10_000, UsedBytes = used, WarningBeforeBytes = 100
    };

    [Fact]
    public void WarnsWhenThePaceEndsTheQuotaBeforeItRenews()
    {
        // Half the quota in ten days: the rest lasts ten more.
        var runOut = QuotaForecast.RunsOutEarly(Monthly(5_000), At(12, 11));
        Assert.Equal(new QuotaRunOut(new(2026, 12, 21), new(2027, 1, 1)), runOut);
    }

    [Fact]
    public void StaysQuietWhenTheQuotaLastsOrEndsWithinADayOfRenewal()
    {
        Assert.Null(QuotaForecast.RunsOutEarly(Monthly(3_000), At(12, 11)));
        Assert.Null(QuotaForecast.RunsOutEarly(Monthly(3_300), At(12, 11)));
    }

    [Fact]
    public void NeedsThreeDaysAndAFifthOfTheQuotaBeforeJudging()
    {
        Assert.Null(QuotaForecast.RunsOutEarly(Monthly(9_000), At(12, 3, 23)));
        Assert.Null(QuotaForecast.RunsOutEarly(Monthly(1_999), At(12, 4)));
        Assert.NotNull(QuotaForecast.RunsOutEarly(Monthly(2_000), At(12, 4)));
    }

    [Fact]
    public void RenewalFollowsTheResetDayInShortMonths()
    {
        var january = QuotaForecast.RunsOutEarly(Monthly(8_000, 31, "2026-01-31"), At(2, 10));
        Assert.Equal(new DateTime(2026, 2, 28), january?.Renews);
        var february = QuotaForecast.RunsOutEarly(Monthly(8_000, 31, "2026-02-28"), At(3, 10));
        Assert.Equal(new DateTime(2026, 3, 31), february?.Renews);
    }

    [Fact]
    public void IgnoresCountersWithoutARunningMonthlyQuota()
    {
        var now = At(12, 11);
        void Quiet(Action<Counter> change)
        {
            var counter = Monthly(5_000);
            change(counter);
            Assert.Null(QuotaForecast.RunsOutEarly(counter, now));
        }
        Quiet(counter => counter.Period = QuotaPeriod.Manual);
        Quiet(counter => counter.Period = QuotaPeriod.Daily);
        Quiet(counter => counter.State = CounterState.Paused);
        Quiet(counter => counter.LimitBytes = null);
        Quiet(counter => counter.PeriodKey = null);
        Quiet(counter => counter.PeriodKey = "broken");
        Quiet(counter => counter.WarningDelivered = true);
        Quiet(counter => counter.UsedBytes = 10_000);
        Assert.Null(QuotaForecast.RunsOutEarly(Monthly(5_000, key: "2027-01-01"), now));
    }

    [Fact]
    public void WarnsOncePerPeriod()
    {
        var counter = Monthly(5_000);
        Assert.NotNull(QuotaForecast.TakeEarlyWarning(counter, At(12, 11)));
        Assert.Null(QuotaForecast.TakeEarlyWarning(counter, At(12, 12)));
        Assert.True(counter.AdvancePeriod(At(1, 1).AddYears(1)));
        counter.UsedBytes = 5_000;
        Assert.NotNull(QuotaForecast.TakeEarlyWarning(counter, At(1, 11).AddYears(1)));
    }
}
