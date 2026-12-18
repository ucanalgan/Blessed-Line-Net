using BlessedLine.Core;
using Xunit;

namespace BlessedLine.Core.Tests;

public class CounterTests
{
    [Fact]
    public void SteamThresholdsUseDecimalBytes()
    {
        var counter = new Counter { LimitBytes = 1_000_000_000, WarningBeforeBytes = 100_000_000 };
        Assert.Null(counter.Add(899_999_999, 0));
        Assert.Equal(CounterEvent.Warning, counter.Add(1, 0));
        Assert.Equal(CounterEvent.Limit, counter.Add(100_000_000, 0));
        Assert.Null(counter.Add(1, 0));
    }

    [Fact]
    public void SingleLargeSampleEmitsOnlyLimit()
    {
        var counter = new Counter { LimitBytes = 1_000_000_000, WarningBeforeBytes = 100_000_000 };
        Assert.Equal(CounterEvent.Limit, counter.Add(1_000_000_000, 0));
        Assert.True(counter.WarningDelivered);
    }

    [Fact]
    public void ExtensionKeepsUsedBytesAndRearmsLimit()
    {
        var counter = new Counter { LimitBytes = 1_000_000_000, WarningBeforeBytes = 100_000_000 };
        counter.Add(1_000_000_000, 0);
        counter.Extend(100_000_000);
        Assert.Equal(1_000_000_000, counter.UsedBytes);
        Assert.Equal(CounterEvent.Limit, counter.Add(100_000_000, 0));
    }

    [Fact]
    public void PausedCounterDoesNotAccumulate()
    {
        var counter = new Counter { State = CounterState.Paused };
        Assert.Null(counter.Add(100, 100));
        Assert.Equal(0, counter.UsedBytes);
    }

    [Fact]
    public void EditableWarningCanBeReevaluatedWithoutNewTraffic()
    {
        var counter = new Counter { LimitBytes = 1_000_000_000 };
        Assert.Equal(100_000_000, counter.WarningBeforeBytes);
        Assert.Null(counter.Add(850_000_000, 0));
        counter.WarningBeforeBytes = 150_000_000;
        Assert.Equal(CounterEvent.Warning, counter.EvaluateThreshold());
        Assert.Null(counter.EvaluateThreshold());
        Assert.Equal(CounterEvent.Limit, counter.Add(150_000_000, 0));
    }

    [Fact]
    public void DisabledWarningStillReportsLimitAndExtensionRearmsIt()
    {
        var counter = new Counter { LimitBytes = 500_000_000, WarningBeforeBytes = 0 };
        Assert.Null(counter.Add(499_999_999, 0));
        Assert.Equal(CounterEvent.Limit, counter.Add(1, 0));
        counter.Extend(200_000_000);
        Assert.Null(counter.EvaluateThreshold());
        Assert.Equal(CounterEvent.Limit, counter.Add(200_000_000, 0));
        Assert.Equal(0, Units.ParseMegabytes("0,0", allowZero: true));
        Assert.Throws<FormatException>(() => Units.ParseMegabytes("0,0"));
    }

    [Fact]
    public void TurkishDecimalInputUsesMegabytes()
    {
        Assert.Equal(1_500_000, Units.ParseMegabytes("1,5"));
    }

    [Fact]
    public void DailyPeriodResetsOnNewDayAndIgnoresClockRollback()
    {
        var tz = TimeSpan.FromHours(3);
        var counter = new Counter { LimitBytes = 1_000_000_000 };
        counter.Add(1_000_000_000, 0);
        Assert.True(counter.LimitDelivered);

        counter.SetPeriod(QuotaPeriod.Daily, 1, new DateTimeOffset(2026, 12, 18, 22, 0, 0, tz));
        Assert.Equal("2026-12-18", counter.PeriodKey);
        Assert.False(counter.AdvancePeriod(new DateTimeOffset(2026, 12, 18, 23, 59, 59, tz)));
        Assert.Equal(1_000_000_000, counter.UsedBytes);

        Assert.True(counter.AdvancePeriod(new DateTimeOffset(2026, 12, 19, 0, 0, 0, tz)));
        Assert.Equal("2026-12-19", counter.PeriodKey);
        Assert.Equal(0, counter.UsedBytes);
        Assert.False(counter.LimitDelivered);
        Assert.False(counter.WarningDelivered);

        counter.Add(50_000_000, 0);
        // Clock rolled back to yesterday (e.g. manual clock change or DST): must not reset again.
        Assert.False(counter.AdvancePeriod(new DateTimeOffset(2026, 12, 18, 23, 30, 0, tz)));
        Assert.Equal(50_000_000, counter.UsedBytes);
        Assert.Equal("2026-12-19", counter.PeriodKey);
    }

    [Fact]
    public void MonthlyPeriodDay31ClampsInShortAndLeapMonths()
    {
        var tz = TimeSpan.FromHours(3);
        var counter = new Counter { LimitBytes = 500_000_000 };
        counter.SetPeriod(QuotaPeriod.Monthly, 31, new DateTimeOffset(2026, 1, 31, 12, 0, 0, tz));
        Assert.Equal("2026-01-31", counter.PeriodKey);

        counter.Add(100_000_000, 0);
        Assert.False(counter.AdvancePeriod(new DateTimeOffset(2026, 2, 27, 23, 59, 0, tz)));
        Assert.Equal(100_000_000, counter.UsedBytes);

        // Non-leap February clamps day 31 to Feb 28.
        Assert.True(counter.AdvancePeriod(new DateTimeOffset(2026, 2, 28, 0, 1, 0, tz)));
        Assert.Equal("2026-02-28", counter.PeriodKey);
        Assert.Equal(0, counter.UsedBytes);

        counter.Add(200_000_000, 0);
        Assert.False(counter.AdvancePeriod(new DateTimeOffset(2026, 3, 30, 12, 0, 0, tz)));
        Assert.True(counter.AdvancePeriod(new DateTimeOffset(2026, 3, 31, 0, 0, 0, tz)));
        Assert.Equal("2026-03-31", counter.PeriodKey);
        Assert.Equal(0, counter.UsedBytes);

        // Leap year 2028 clamps day 31 to Feb 29 (not Feb 28).
        Assert.Equal("2028-01-31", Counter.ComputePeriodKey(QuotaPeriod.Monthly, 31, new DateTimeOffset(2028, 2, 28, 12, 0, 0, tz)));
        Assert.Equal("2028-02-29", Counter.ComputePeriodKey(QuotaPeriod.Monthly, 31, new DateTimeOffset(2028, 2, 29, 0, 0, 0, tz)));
    }

    [Fact]
    public void MonthlyPeriodAcrossOfflineMonthsResetsOnceAndManualNeverResets()
    {
        var tz = TimeSpan.FromHours(3);
        var counter = new Counter { LimitBytes = 1_000_000_000 };
        counter.SetPeriod(QuotaPeriod.Monthly, 15, new DateTimeOffset(2026, 1, 16, 10, 0, 0, tz));
        Assert.Equal("2026-01-15", counter.PeriodKey);
        counter.Add(400_000_000, 0);

        // App stays closed until April 10 -> jumps to 2026-03-15 period and resets once.
        Assert.True(counter.AdvancePeriod(new DateTimeOffset(2026, 4, 10, 9, 0, 0, tz)));
        Assert.Equal("2026-03-15", counter.PeriodKey);
        Assert.Equal(0, counter.UsedBytes);
        Assert.False(counter.AdvancePeriod(new DateTimeOffset(2026, 4, 14, 23, 59, 0, tz)));

        var manual = new Counter { LimitBytes = 1_000_000_000 };
        manual.Add(250_000_000, 0);
        Assert.False(manual.AdvancePeriod(new DateTimeOffset(2027, 1, 1, 0, 0, 0, tz)));
        Assert.Equal(250_000_000, manual.UsedBytes);
    }
}
