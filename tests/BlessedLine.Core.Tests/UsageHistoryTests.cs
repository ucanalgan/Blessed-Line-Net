using BlessedLine.Core;
using Xunit;

namespace BlessedLine.Core.Tests;

public sealed class UsageHistoryTests
{
    [Fact]
    public void QuotaInsightUsesOnlyRecentAttributedDownloadsAndSuppressesIncompleteMeasurement()
    {
        var directory = Directory.CreateTempSubdirectory("blessed-history-");
        try
        {
            var store = new UsageHistory(Path.Combine(directory.FullName, "history.db"));
            var now = new DateTimeOffset(2026, 11, 28, 0, 9, 0, TimeSpan.FromHours(3));
            UsagePoint Point(int minutesAgo, string category, long received, long sent, UsageQuality quality = UsageQuality.Complete)
            {
                var time = now.AddMinutes(-minutesAgo);
                return new(UsagePoint.LocalDay(time), time.ToUnixTimeSeconds() / 60, category, received, sent, quality);
            }
            store.Write([Point(75, "a:old", 500, 0), Point(20, "a:upload", 1, 300),
                Point(2, "a:(unattributed)", 1000, 0), Point(3, "a:(system)", 2000, 0), Point(18, "a:chrome", 30, 0),
                Point(2, "a:chrome", 5, 0), Point(61, "q:apps", 0, 0, UsageQuality.EventsLost)], now);
            Assert.Equal("chrome", store.TopDownloader(now));
            store.Write([Point(2, "q:apps", 0, 0, UsageQuality.Unavailable)], now);
            Assert.Null(store.TopDownloader(now));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void RollupsKeepTotalsAndQualityWithoutDuplicatingRecords()
    {
        var directory = Directory.CreateTempSubdirectory("blessed-history-");
        try
        {
            var db = new UsageHistory(Path.Combine(directory.FullName, "history.db"));
            var first = new DateTimeOffset(2026, 6, 1, 17, 12, 0, TimeSpan.FromHours(3));
            var day = UsagePoint.LocalDay(first);
            var minute = first.ToUnixTimeSeconds() / 60;
            db.Write([new(day, minute, "n:one", 120, 80, UsageQuality.Complete),
                      new(day, minute + 1, "n:one", 200, 30, UsageQuality.EventsLost),
                      new(day, minute, "a:app", 65, 20, UsageQuality.Complete)], first);
            db.Write([], first.AddDays(4));
            var hour = Assert.Single(db.Read(day, day, "n:one", hourly: true));
            Assert.Equal(320, hour.Download);
            Assert.Equal(110, hour.Upload);
            Assert.Equal(UsageQuality.Aggregated | UsageQuality.EventsLost, hour.Quality);
            db.Write([], first.AddDays(64));
            var daily = Assert.Single(db.Read(day, day, "n:one", hourly: true));
            Assert.Equal(0, daily.Minute);
            Assert.Equal(320, daily.Download);
            Assert.Equal("a:app", Assert.Single(db.Read(day, day, "a:", byCategory: true)).Category);
            db.Write([], first.AddDays(368));
            Assert.Empty(db.Read(day, day, "n:one"));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void CsvSeparatesTrafficDirectionsAndNeutralizesFormulas()
    {
        using var output = new StringWriter();
        UsageCsv.Write(output, [new(20261128, 10, "a:=unsafe", 150, 12, UsageQuality.Unavailable)]);
        Assert.Contains("download_bytes,upload_bytes", output.ToString());
        Assert.Contains("application,\"'=unsafe\",150,12,1", output.ToString());
    }

    [Fact]
    public void PingSeparatesTheLoadComparisonFromLossAndJitter()
    {
        var now = DateTimeOffset.UtcNow;
        var data = new PingSample[] { new(now, 10, 0, 0), new(now, 16, 0, 0), new(now, null, 0, 0),
            new(now, 88, 0, 500_000), new(now, 92, 0, 600_000) };
        var stats = PingHistory.Summarize(data);
        Assert.Equal(.2, stats.Loss, 5);
        Assert.Equal(5, stats.Jitter);
        Assert.Equal(13, stats.Idle);
        Assert.Equal(90, stats.Loaded);
    }
}
