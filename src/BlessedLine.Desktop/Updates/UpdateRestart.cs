using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using BlessedLine.Core;

namespace BlessedLine.Desktop;

/// <summary>
/// Last step of an update. Runs after the window and counters have closed: swaps the staged files, starts the new
/// version and waits until it reports that it came up. Otherwise the previous files return and the old version starts.
/// </summary>
internal static class UpdateRestart
{
    internal const string UpdatedArgument = "--updated";
    internal const string FailedArgument = "--update-failed";
    private const string ReadyEvent = @"Local\BlessedLine.Updated";
    private static UpdateFile[]? _pending;

    internal static void Schedule(UpdateFile[] files) => _pending = files;

    internal static void Run()
    {
        if (_pending is not { } files) return;
        var root = AppUpdater.Root;
        var executable = Environment.ProcessPath!;
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, ReadyEvent);
        ready.Reset();
        try { UpdateInstaller.Apply(root, files); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Debug.WriteLine(ex);
            Process.Start(executable, FailedArgument)?.Dispose();
            return;
        }

        if (CameUp(executable, ready)) return;
        try { UpdateInstaller.Revert(root, files); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
        Process.Start(executable, FailedArgument)?.Dispose();
    }

    private static bool CameUp(string executable, EventWaitHandle ready)
    {
        try
        {
            using var process = Process.Start(executable, UpdatedArgument);
            for (var i = 0; i < 160; i++)
            {
                if (ready.WaitOne(250)) return true;
                if (process.HasExited) return false;
            }
            process.Kill();
            process.WaitForExit(5000);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { Debug.WriteLine(ex); }
        return false;
    }

    /// <summary>Called by the new version once its window is up.</summary>
    internal static void ReportReady()
    {
        if (!EventWaitHandle.TryOpenExisting(ReadyEvent, out var ready)) return;
        using (ready) ready.Set();
    }

    /// <summary>Removes replaced files. The previous process may hold them a little longer; a later start retries.</summary>
    internal static void CleanUp()
    {
        try { UpdateInstaller.Clean(AppUpdater.Root); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
    }
}
