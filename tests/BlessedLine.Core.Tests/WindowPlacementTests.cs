using BlessedLine.Core;
using Xunit;

namespace BlessedLine.Core.Tests;

public sealed class WindowPlacementTests
{
    private static readonly WorkArea Primary = new(0, 0, 1920, 1040);
    private static readonly WorkArea RightMonitor = new(1920, 0, 1920, 1040);
    private static readonly WorkArea LeftMonitor = new(-1920, 0, 1920, 1040);

    [Fact]
    public void CentersDefaultSizeWhenNoSavedState()
    {
        var bounds = WindowPlacement.ResolveMain(null, null, null, null, 550, 420, [Primary]);
        Assert.Equal(550, bounds.Width);
        Assert.Equal(550, bounds.Height);
        Assert.Equal((1920 - 550) / 2.0, bounds.Left);
        Assert.Equal((1040 - 550) / 2.0, bounds.Top);
    }

    [Fact]
    public void RestoresSavedPositionAndSizeWithinPrimaryMonitor()
    {
        var bounds = WindowPlacement.ResolveMain(120, 80, 760, 640, 550, 420, [Primary]);
        Assert.Equal(new WindowBounds(120, 80, 760, 640), bounds);
    }

    [Fact]
    public void PreservesPositionOnSecondaryAndNegativeCoordinateMonitors()
    {
        var right = WindowPlacement.ResolveMain(2100, 100, 700, 600, 550, 420, [Primary, RightMonitor], primaryIndex: 0);
        Assert.Equal(new WindowBounds(2100, 100, 700, 600), right);

        var left = WindowPlacement.ResolveMain(-1500, 120, 680, 580, 550, 420, [LeftMonitor, Primary], primaryIndex: 1);
        Assert.Equal(new WindowBounds(-1500, 120, 680, 580), left);
    }

    [Fact]
    public void MovesWindowToPrimaryMonitorWhenPreviousMonitorDisconnected()
    {
        var bounds = WindowPlacement.ResolveMain(2400, 150, 720, 620, 550, 420, [Primary]);
        Assert.Equal(720, bounds.Width);
        Assert.Equal(620, bounds.Height);
        Assert.Equal((1920 - 720) / 2.0, bounds.Left);
        Assert.Equal((1040 - 620) / 2.0, bounds.Top);
    }

    [Fact]
    public void ClampsPartiallyOffscreenWindowInsideItsMonitor()
    {
        var bounds = WindowPlacement.ResolveMain(1700, 800, 600, 500, 550, 420, [Primary]);
        Assert.Equal(600, bounds.Width);
        Assert.Equal(500, bounds.Height);
        Assert.Equal(1920 - 600, bounds.Left);
        Assert.Equal(1040 - 500, bounds.Top);
    }

    [Fact]
    public void ClampsUndersizedOversizedAndNonFiniteValues()
    {
        var small = WindowPlacement.ResolveMain(50, 50, 200, 200, 550, 420, [Primary]);
        Assert.Equal(420, small.Width);
        Assert.Equal(420, small.Height);

        var huge = WindowPlacement.ResolveMain(50, 50, 5000, 3000, 550, 420, [Primary]);
        Assert.Equal(1920, huge.Width);
        Assert.Equal(1040, huge.Height);

        var corrupt = WindowPlacement.ResolveMain(double.NaN, double.PositiveInfinity, -10, double.NaN, 550, 420, [Primary]);
        Assert.Equal(550, corrupt.Width);
        Assert.Equal(550, corrupt.Height);
        Assert.Equal((1920 - 550) / 2.0, corrupt.Left);
        Assert.Equal((1040 - 550) / 2.0, corrupt.Top);
    }
}
