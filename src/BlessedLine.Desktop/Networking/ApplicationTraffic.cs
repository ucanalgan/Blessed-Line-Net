using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

namespace BlessedLine.Desktop;

internal readonly record struct AppTraffic(string? Path, long Received, long Sent, bool Service = false)
{
    /// <summary>Adds a sample of the same path; it counts as a service only while every sample came from one.</summary>
    internal AppTraffic Add(AppTraffic other) => this with
    {
        Received = Received + other.Received,
        Sent = Sent + other.Sent,
        Service = Service && other.Service
    };
}

internal sealed class ApplicationTraffic : IDisposable
{
    internal const int MaxApplications = 2048;
    private const string Unattributed = "<unknown>";
    private readonly object _gate = new();
    private readonly Dictionary<int, ProcessIdentity> _processes = new();
    private readonly Dictionary<int, Launch> _launches = new();
    private readonly int _desktop;
    private readonly Dictionary<string, AppTraffic> _traffic = new(StringComparer.OrdinalIgnoreCase);
    private readonly Thread _worker;
    private TraceEventSession? _session;
    private bool _disposed;
    private volatile bool _failed;
    public bool Failed => _failed;
    private string _status = "MeasurementStarting";

    private sealed record ProcessIdentity(string? Path, DateTime StartedUtc, DateTime RetryAfterUtc = default, bool Service = false);

    /// <summary>What the kernel reported when a process started; still known after a short-lived process has exited.</summary>
    private sealed record Launch(int Session, DateTime StartedUtc, string? Path = null);

    private static int CurrentSession()
    {
        using var process = Process.GetCurrentProcess();
        return process.SessionId;
    }

    /// <param name="session">Session whose programs may be named; the helper itself can live in session 0.</param>
    public ApplicationTraffic(int? session = null)
    {
        _desktop = session ?? CurrentSession();
        _worker = new Thread(ReadEvents) { IsBackground = true, Name = "BlessedLine ETW" };
        _worker.Start();
    }

    public (string Status, AppTraffic[] Traffic) Drain()
    {
        lock (_gate)
        {
            var lost = 0;
            try { lost = _session?.EventsLost ?? 0; }
            catch (COMException) { }
            var status = lost > 0 ? $"EventsLost\t{lost}" : _status;
            var batch = _traffic.Values.ToArray();
            _traffic.Clear();
            return (status, batch);
        }
    }

    private void ReadEvents()
    {
        // Reusing the name for this desktop session also recovers our logger after a crash.
        try
        {
            using var session = new TraceEventSession($"BlessedLine.ApplicationTraffic.{_desktop}") { BufferSizeMB = 8 };
            session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP | KernelTraceEventParser.Keywords.Process |
                KernelTraceEventParser.Keywords.ImageLoad);
            var parser = session.Source.Kernel;
            parser.ProcessStart += e =>
            {
                _processes.Remove(e.ProcessID);
                if (_launches.Count >= 4096) _launches.Clear();
                _launches[e.ProcessID] = new(e.SessionID, e.TimeStamp.ToUniversalTime());
            };
            // The first image a new process maps is its own executable.
            parser.ImageLoad += e =>
            {
                if (_launches.TryGetValue(e.ProcessID, out var launch) && launch.Path is null &&
                    e.FileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    _launches[e.ProcessID] = launch with { Path = e.FileName };
            };
            parser.ProcessStop += e => _processes.Remove(e.ProcessID);
            // TraceEvent repairs ProcessID from the TCP/UDP event payload in Fixup.
            parser.TcpIpSend += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: true);
            parser.TcpIpRecv += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: false);
            parser.TcpIpSendIPV6 += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: true);
            parser.TcpIpRecvIPV6 += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: false);
            parser.UdpIpSend += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: true);
            parser.UdpIpRecv += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: false);
            parser.UdpIpSendIPV6 += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: true);
            parser.UdpIpRecvIPV6 += e => Observe(e.ProcessID, e.TimeStamp, e.saddr, e.daddr, e.size, upload: false);

            lock (_gate)
            {
                if (_disposed)
                    return;

                _session = session;
                _status = "MeasurementActive";
            }

            try
            {
                session.Source.Process();
                lock (_gate)
                    _status = "MeasurementStopped";
            }
            finally
            {
                lock (_gate)
                    _session = null;
            }
        }
        catch (Exception ex)
        {
            _failed = true;
            Debug.WriteLine(ex);
            lock (_gate)
                _status = "MeasurementFailed";
        }
    }

    private void Observe(int pid, DateTime time, IPAddress local, IPAddress remote, int bytes, bool upload)
    {
        if (bytes <= 0 || IsLoopback(local) || IsLoopback(remote))
            return;

        var utc = time.ToUniversalTime();
        var identity = Resolve(pid, utc);
        var path = identity is not null && identity.StartedUtc <= utc ? identity.Path : null;
        var key = path ?? Unattributed;

        lock (_gate)
        {
            if (_traffic.Count >= MaxApplications && !_traffic.ContainsKey(key))
            {
                key = Unattributed;
                path = null;
            }
            var sample = new AppTraffic(path, upload ? 0 : bytes, upload ? bytes : 0, path is not null && identity!.Service);
            _traffic[key] = _traffic.TryGetValue(key, out var old) ? old.Add(sample) : sample;
        }
    }

    private ProcessIdentity? Resolve(int pid, DateTime now)
    {
        // PID 0 (Idle) and 4 (System) are the Windows kernel: its traffic (file sharing, discovery) has no EXE of its own.
        if (pid <= 4)
            return new ProcessIdentity(ApplicationName.SystemPath, DateTime.MinValue);
        if (_processes.TryGetValue(pid, out var found) && (found.Path is not null || found.RetryAfterUtc > now))
            return found;

        if (_processes.Count >= 4096)
            _processes.Clear();

        try
        {
            using var process = Process.GetProcessById(pid);
            var (path, service) = ConnectedApps.TrafficSource(pid, process.SessionId);
            found = new ProcessIdentity(path, process.StartTime.ToUniversalTime(), now.AddSeconds(2), service);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            found = new ProcessIdentity(null, DateTime.MaxValue, now.AddSeconds(2));
        }
        if (found.Path is null && _launches.TryGetValue(pid, out var started) && started.Path is { } image &&
            Path.IsPathFullyQualified(image) && (started.Session == _desktop || started.Session == 0))
            found = new ProcessIdentity(image, started.StartedUtc, Service: started.Session == 0);
        _processes[pid] = found;
        return found;
    }

    private static bool IsLoopback(IPAddress address) =>
        IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

    public void Dispose()
    {
        TraceEventSession? session;
        lock (_gate)
        {
            _disposed = true;
            session = _session;
        }
        try { session?.Stop(); }
        catch (Exception ex) when (ex is COMException or ObjectDisposedException) { Debug.WriteLine(ex); }
    }
}

internal static class ApplicationName
{
    /// <summary>Stand-in path for traffic that the Windows kernel sends itself; never a real file.</summary>
    internal const string SystemPath = "<system>";

    public static string GroupFromName(string name) => name.ToLowerInvariant() switch
    {
        "chrome" or "chrome_crashpad_handler" or "chrome_proxy" => "Chrome",
        "msedge" or "msedge_proxy" => "Edge",
        "firefox" or "firefox-bin" or "firefoxcrashreporter" => "Firefox",
        "steam" or "steamwebhelper" or "steamservice" => "Steam",
        "discord" or "discordcanary" or "discordptb" => "Discord",
        "riotclientservices" or "riotclientux" or "riotclientuxrender" => "Riot Client",
        "ms-teams" or "teams" or "msteams" => "Teams",
        "whatsapp" or "whatsapp.root" or "whatsapp.desktop" => "WhatsApp",
        _ => name
    };

    public static string FromPath(string? path)
    {
        if (path is null) return TextCatalog.Format("Unattributed");
        if (path == SystemPath) return TextCatalog.Format("SystemTraffic");
        var executable = Path.GetFileNameWithoutExtension(path);
        return executable.ToLowerInvariant() switch
        {
            "chrome" => "Chrome",
            "msedge" => "Edge",
            "firefox" => "Firefox",
            "whatsapp" or "whatsapp.root" or "whatsapp.desktop" => "WhatsApp",
            "steam" => "Steam",
            "steamwebhelper" => "Steam Web",
            "discord" => "Discord",
            "ms-teams" or "teams" => "Teams",
            "chatgpt" => "ChatGPT",
            "codex" => "Codex",
            "svchost" => TextCatalog.Format("WindowsService"),
            "pwsh" or "powershell" => "PowerShell",
            "blessedline" => "BlessedLine",
            _ => executable.Length <= 25 ? executable : executable[..24] + "…"
        };
    }
}
