using Xunit;

namespace BlessedLine.Core.Tests;

public sealed class PingDisplayTests
{
    private static long? Current(params long?[] values) =>
        PingHistory.Current(values.Select(value => new PingSample(DateTimeOffset.UnixEpoch, value, 0, 0)).ToArray());

    [Fact]
    public void OneSlowReplyDoesNotMoveTheValue() => Assert.Equal(28, Current(27, 29, 28, 400, 28));

    [Fact]
    public void ASustainedChangeShowsUp() => Assert.Equal(120, Current(28, 28, 120, 121, 119, 122));

    [Fact]
    public void ValueDisappearsOnlyAfterThreeLostAnswers()
    {
        Assert.Null(Current());
        Assert.Equal(28, Current(28, null, null));
        Assert.Null(Current(28, 28, null, null, null));
    }
}
