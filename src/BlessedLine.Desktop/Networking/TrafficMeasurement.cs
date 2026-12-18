using System.Security.Principal;

namespace BlessedLine.Desktop;

internal sealed class TrafficMeasurement : IDisposable
{
    private ApplicationTraffic? _direct;
    private TrafficHelper? _helper;
    private readonly bool _isolated = Environment.GetCommandLineArgs().Contains("--isolated-measurement");
    internal bool Elevated { get; } = IsAdministrator();
    private bool CaptureDirectly => Elevated && !_isolated;
    internal bool CanStart => CaptureDirectly ? _direct is null || _direct.Failed : _helper is null || _helper.Finished || !_helper.Capturing;

    internal void Start()
    {
        if (!CanStart) return;
        if (CaptureDirectly)
        {
            _direct?.Dispose();
            _direct = new ApplicationTraffic();
        }
        else
        {
            _helper?.Dispose();
            _helper = new TrafficHelper(captureTraffic: true);
            _ = _helper.StartAsync();
        }
    }

    internal (string Status, AppTraffic[] Traffic)? Drain() => _direct?.Drain() ?? _helper?.Drain();

    internal Task<PolicyResult> ApplyPolicyAsync(PolicyRequest request)
    {
        if (Elevated) return Task.Run(() => ApplicationPolicy.ExecuteAsync(request));
        if (_helper is null || _helper.Finished)
        {
            _helper?.Dispose();
            _helper = new TrafficHelper(captureTraffic: false);
            _ = _helper.StartAsync();
        }
        return _helper.ApplyAsync(request);
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    internal void Stop()
    {
        _direct?.Dispose();
        _direct = null;
        _helper?.Dispose();
        _helper = null;
    }

    public void Dispose() => Stop();
}
