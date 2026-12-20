using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using System.Xml.Linq;

namespace BlessedLine.Desktop;

/// <summary>
/// Lets the elevated measurement helper start without a UAC prompt, after the user allowed it once.
/// A scheduled task runs a copy kept under Program Files, where only administrators can write, so nothing
/// that can merely change the portable folder gains elevation. The task runs as SYSTEM rather than as the elevated
/// user: a user task inherits HKCU environment variables, and .NET loads code named there (startup hooks, profilers).
/// The copy only serves the desktop executable and account recorded at setup, through the typed protocol in
/// <see cref="TrafficHelper"/>.
/// </summary>
internal static class QuietHelper
{
    internal const string TaskArgument = "--task";
    internal const string InstallArgument = "--install-helper";
    internal const string RemoveArgument = "--remove-helper";

    // Raise when the helper protocol or capture code changes; the next start then refreshes the copy with one prompt.
    private const int Revision = 3;
    private const string TaskName = "BlessedLine Helper";
    private const int MaximumFiles = 1000;
    private const long MaximumBytes = 500L * 1024 * 1024;

    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), TaskName);
    private static readonly string Executable = Path.Combine(Folder, "BlessedLine.exe");
    private static readonly string OwnerFile = Path.Combine(Folder, "owner.json");

    // Runtime makes a .NET security update reach the privileged copy too.
    private sealed record Owner(int Revision, string User, string Desktop, string? Runtime = null);

    /// <summary>The user turned prompt-free measurement on for this account.</summary>
    internal static bool Enabled => ReadOwner() is { } owner && owner.User == CurrentUser();

    private static bool Current => ReadOwner() is { Revision: Revision } owner && owner.User == CurrentUser() &&
        owner.Runtime == Environment.Version.ToString() &&
        string.Equals(owner.Desktop, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>The desktop executable this helper may serve.</summary>
    internal static string? ExpectedDesktop => IsCopy ? ReadOwner()?.Desktop : Environment.ProcessPath;

    /// <summary>True inside the privileged copy.</summary>
    internal static bool IsCopy => IsHelperPath(Environment.ProcessPath);

    /// <summary>The account the privileged copy works for; null in the desktop app.</summary>
    internal static SecurityIdentifier? ServedUser => IsCopy && ReadOwner() is { } owner ? new(owner.User) : null;

    private static bool IsHelper(int pid) => IsHelperPath(ConnectedApps.AnyImagePath(pid));

    private static bool IsHelperPath(string? path) => string.Equals(path, Executable, StringComparison.OrdinalIgnoreCase);

    /// <summary>Starts the helper through the task; false means the caller has to ask for elevation itself.</summary>
    internal static bool TryStart(string mode, Guid pipe)
    {
        if (!Enabled || (!Current && !Elevate(InstallArgument))) return false;
        try
        {
            WithTasks(folder => folder.GetTask(TaskName).Run(new[] { mode, pipe.ToString("N"), Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture) }));
            return true;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            Debug.WriteLine(ex);
            return false;
        }
    }

    /// <summary>Runs the one-time setup or removal elevated. Blocks while Windows asks for permission.</summary>
    internal static bool Elevate(string action)
    {
        try
        {
            var executable = Environment.ProcessPath ?? throw new InvalidOperationException();
            using var process = Process.Start(new ProcessStartInfo(executable, $"{action} {CurrentUser()}")
                { UseShellExecute = true, Verb = "runas" });
            if (process is null || !process.WaitForExit(TimeSpan.FromMinutes(2))) return false;
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            Debug.WriteLine(ex);
            return false;
        }
    }

    /// <summary>Elevated side of <see cref="Elevate"/>. Returns the process exit code.</summary>
    internal static int RunSetup(string action, string user)
    {
        try
        {
            // Approving with another administrator's password would register the task for the wrong account.
            if (user != CurrentUser()) return 2;
            Remove();
            if (action == InstallArgument) Install(user);
            return 0;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            Debug.WriteLine(ex);
            if (action == InstallArgument) try { Remove(); } catch (Exception cleanup) when (IsExpected(cleanup)) { Debug.WriteLine(cleanup); }
            return 1;
        }
    }

    private static void Install(string user)
    {
        var desktop = Environment.ProcessPath ?? throw new InvalidOperationException();
        var source = new DirectoryInfo(Path.GetDirectoryName(desktop)!);
        var files = source.EnumerateFiles("*", SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(source.FullName, file.FullName).StartsWith('.'))
            .Take(MaximumFiles + 1).ToArray();
        // An executable dropped straight into a busy folder would drag unrelated files along.
        if (files.Length > MaximumFiles || files.Sum(file => file.Length) > MaximumBytes)
            throw new IOException("BlessedLine must be in a folder of its own.");

        foreach (var file in files)
        {
            var target = Path.Combine(Folder, Path.GetRelativePath(source.FullName, file.FullName));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            file.CopyTo(target, overwrite: true);
        }
        Register(user);
        File.WriteAllText(OwnerFile, JsonSerializer.Serialize(new Owner(Revision, user, desktop, Environment.Version.ToString())));
    }

    private static void Register(string user)
    {
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        var definition = new XElement(ns + "Task", new XAttribute("version", "1.2"),
            new XElement(ns + "RegistrationInfo",
                new XElement(ns + "Description", "Starts BlessedLine's traffic measurement without asking for administrator permission each time.")),
            new XElement(ns + "Principals", new XElement(ns + "Principal", new XAttribute("id", "System"),
                new XElement(ns + "UserId", "S-1-5-18"),
                new XElement(ns + "RunLevel", "HighestAvailable"))),
            new XElement(ns + "Settings",
                new XElement(ns + "MultipleInstancesPolicy", "Parallel"),
                new XElement(ns + "DisallowStartIfOnBatteries", false),
                new XElement(ns + "StopIfGoingOnBatteries", false),
                new XElement(ns + "AllowStartOnDemand", true),
                new XElement(ns + "ExecutionTimeLimit", "PT0S"),
                new XElement(ns + "Priority", 6)),
            new XElement(ns + "Actions", new XAttribute("Context", "System"), new XElement(ns + "Exec",
                new XElement(ns + "Command", Executable),
                new XElement(ns + "Arguments", $"{TaskArgument} $(Arg0) $(Arg1) $(Arg2)"))));
        // Administrators own the task; the user may read and start it but not change what it runs.
        var access = $"D:P(A;;FA;;;BA)(A;;FA;;;SY)(A;;GRGX;;;{user})";
        WithTasks(folder => folder.RegisterTask(TaskName, definition.ToString(), 6, "SYSTEM", null, 5, access));
    }

    private static void Remove()
    {
        try { WithTasks(folder => folder.DeleteTask(TaskName, 0)); }
        catch (Exception ex) when (ex is FileNotFoundException || ex.HResult == unchecked((int)0x80070002)) { }

        foreach (var process in Process.GetProcessesByName("BlessedLine"))
            using (process)
                if (IsHelper(process.Id))
                {
                    process.Kill();
                    process.WaitForExit(5000);
                }
        if (Directory.Exists(Folder)) Directory.Delete(Folder, recursive: true);
    }

    private static void WithTasks(Action<dynamic> action)
    {
        var service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)!)!;
        try
        {
            ((dynamic)service).Connect();
            action(((dynamic)service).GetFolder("\\"));
        }
        finally { Marshal.ReleaseComObject(service); }
    }

    private static Owner? ReadOwner()
    {
        try { return File.Exists(Executable) ? JsonSerializer.Deserialize<Owner>(File.ReadAllText(OwnerFile)) : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    private static string CurrentUser()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User?.Value ?? "";
    }

    private static bool IsExpected(Exception ex) => ex is IOException or UnauthorizedAccessException or COMException or
        Win32Exception or InvalidOperationException or ArgumentException or System.Reflection.TargetInvocationException or
        Microsoft.CSharp.RuntimeBinder.RuntimeBinderException;
}
