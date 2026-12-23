using System.Windows.Media;

namespace BlessedLine.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // The scheduled task forwards caller-supplied text, so nothing but a helper request may follow its marker.
        var scheduled = args is [QuietHelper.TaskArgument, ..];
        if (scheduled) args = args[1..];
        if (args is ["--traffic" or "--policy-only", var pipe, var owner] &&
            Guid.TryParseExact(pipe, "N", out var id) && int.TryParse(owner, out var parent))
        {
            MemoryBudget.Apply(MemoryBudget.HelperMiB);
            TrafficHelper.Run(id, parent, args[0] == "--traffic");
            return;
        }
        if (scheduled) return;
        if (args is [QuietHelper.InstallArgument or QuietHelper.RemoveArgument, var user])
        {
            Environment.ExitCode = QuietHelper.RunSetup(args[0], user);
            return;
        }

        MemoryBudget.Apply(MemoryBudget.DesktopMiB);
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
        if (args is [Island.IslandTrial.Argument]) { Island.IslandTrial.Run(); return; }
        if (args is [Island.IslandTrial.MeasureArgument, var report]) { Island.IslandTrial.Measure(report); return; }
        if (args is [Island.IslandTrial.FramesArgument, var folder]) { Island.IslandTrial.SaveFrames(folder); return; }
        var app = new App();
        app.InitializeComponent();
        app.Run();
        UpdateRestart.Run();
    }
}
