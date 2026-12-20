using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace BlessedLine.Desktop;

/// <summary>
/// Round trip to the Internet. Uses whichever public server answers faster, and times a TCP connection
/// instead when the network drops ICMP. The local gateway is measured separately, now and then.
/// </summary>
internal sealed class LatencyProbe
{
    internal sealed record Reading(IPAddress Target, long? Milliseconds, bool Tcp, long? Gateway);

    private static readonly IPAddress[] Servers = [IPAddress.Parse("1.1.1.1"), IPAddress.Parse("8.8.8.8")];
    private const int Timeout = 1500;
    private const int ReconsiderEvery = 20;
    private const int GatewayEvery = 5;
    private IPAddress? _target, _custom;
    private bool _tcp;
    private long? _gateway;
    private int _round, _generation = -1;

    internal async Task<Reading> MeasureAsync(IPAddress? custom, IPAddress? gateway, int generation)
    {
        if (generation != _generation || !Equals(custom, _custom))
        {
            (_generation, _custom, _target, _tcp, _gateway, _round) = (generation, custom, null, false, null, 0);
        }
        var round = _round++;
        if (round % ReconsiderEvery == 0) _tcp = false;
        var local = gateway is not null && round % GatewayEvery == 0 ? PingAsync(gateway) : null;
        var all = custom is null ? Servers : [custom];
        var candidates = _target is null || round % ReconsiderEvery == 0 ? all : [_target];

        var result = _tcp ? null : await BestAsync(candidates, PingAsync);
        if (result is null)
        {
            result = await BestAsync(candidates, ConnectAsync);
            _tcp = result is not null;
        }
        if (local is not null) _gateway = await local;
        _target = result?.Target;
        return new(_target ?? candidates[0], result?.Milliseconds, _tcp, _gateway);
    }

    // Keeps the current server unless another one is clearly faster, so the reading does not hop between them.
    private async Task<(IPAddress Target, long Milliseconds)?> BestAsync(IPAddress[] targets, Func<IPAddress, Task<long?>> measure)
    {
        var times = await Task.WhenAll(targets.Select(target => AwakeAsync(target, measure)));
        (IPAddress Target, long Milliseconds)? best = null;
        for (var i = 0; i < targets.Length; i++)
        {
            if (times[i] is not long time) continue;
            if (targets[i].Equals(_target) && (best is not { } rival || rival.Milliseconds > time * 0.8)) best = (targets[i], time);
            else if (best is not { } current || time < (current.Target.Equals(_target) ? current.Milliseconds * 0.8 : current.Milliseconds))
                best = (targets[i], time);
        }
        return best;
    }

    // After a few idle seconds the Wi-Fi adapter and mobile modem doze, which adds 10-25 ms to the first answer.
    // That answer only wakes the link; the one right after it shows the real round trip.
    private static async Task<long?> AwakeAsync(IPAddress target, Func<IPAddress, Task<long?>> measure) =>
        await measure(target) is { } first ? await measure(target) ?? first : null;

    private static async Task<long?> PingAsync(IPAddress target)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(target, Timeout);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }
        catch (Exception ex) when (ex is PingException or InvalidOperationException) { return null; }
    }

    private static async Task<long?> ConnectAsync(IPAddress target)
    {
        using var limit = new CancellationTokenSource(Timeout);
        using var socket = new Socket(target.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        var clock = Stopwatch.StartNew();
        try
        {
            await socket.ConnectAsync(new IPEndPoint(target, 443), limit.Token);
            return (long)Math.Round(clock.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException) { return null; }
    }
}
