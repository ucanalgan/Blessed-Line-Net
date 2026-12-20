using Xunit;

namespace BlessedLine.Core.Tests;

public sealed class BusyAppsTests
{
    private readonly BusyApps _apps = new();

    private void Run(int seconds, params (string App, long Rate)[] rates)
    {
        for (var i = 0; i < seconds; i++)
            _apps.Sample(rates.ToDictionary(item => item.App, item => item.Rate), 1);
    }

    [Fact]
    public void BackgroundChatterStaysOut()
    {
        Run(60, ("editor", 8_000), ("svchost", 30_000));
        Assert.Empty(_apps.Order);
    }

    [Fact]
    public void HeavyDownloadAppearsWithinSecondsAndLeavesAfterAQuietSpell()
    {
        Run(2, ("steam", 2_000_000));
        Assert.Equal(["steam"], _apps.Order);
        Run(20);
        Assert.Equal(["steam"], _apps.Order);
        Run(30);
        Assert.Empty(_apps.Order);
    }

    [Fact]
    public void ShortPauseDoesNotRemoveTheLeader()
    {
        Run(30, ("steam", 1_000_000));
        Run(12);
        Run(5, ("steam", 1_000_000));
        Assert.Equal(["steam"], _apps.Order);
    }

    [Fact]
    public void SimilarOrAlternatingRatesNeverSwapPlaces()
    {
        Run(10, ("a", 500_000), ("b", 490_000));
        Assert.Equal(["a", "b"], _apps.Order);
        for (var i = 0; i < 60; i++)
        {
            Run(1, ("a", 200_000), ("b", 900_000));
            Run(1, ("a", 900_000), ("b", 200_000));
            Assert.Equal(["a", "b"], _apps.Order);
        }
        Run(60, ("a", 500_000), ("b", 650_000));
        Assert.Equal(["a", "b"], _apps.Order);
    }

    [Fact]
    public void ClearAndLastingLeadTakesTheFrontOnce()
    {
        Run(20, ("a", 300_000), ("b", 250_000), ("c", 200_000));
        Run(3, ("a", 300_000), ("b", 250_000), ("c", 5_000_000));
        Assert.Equal("a", _apps.Order[0]);
        Run(6, ("a", 300_000), ("b", 250_000), ("c", 5_000_000));
        Assert.Equal(["c", "a", "b"], _apps.Order);
    }

    [Fact]
    public void NewcomerReplacesTheWeakestWhenFull()
    {
        Run(20, ("a", 400_000), ("b", 300_000), ("c", 100_000), ("d", 90_000));
        Assert.Equal(["a", "b", "c"], _apps.Order);
        Run(10, ("a", 400_000), ("b", 300_000), ("c", 100_000), ("d", 3_000_000));
        Assert.Equal(["d", "a", "b"], _apps.Order);
    }
}
