namespace BlessedLine.Core;

public readonly record struct PingSample(DateTimeOffset Time, long? Milliseconds, long DownloadRate, long UploadRate);
public readonly record struct PingSummary(int Samples, double Loss, double? Average, double? Jitter, double? Idle, double? Loaded);

public sealed class PingHistory
{
    private readonly Queue<PingSample> _samples = new(120);

    public void Add(PingSample sample)
    {
        while (_samples.TryPeek(out var oldest) && (_samples.Count >= 120 || oldest.Time < sample.Time.AddMinutes(-5)))
            _samples.Dequeue();
        _samples.Enqueue(sample);
    }

    public PingSample[] Read() => _samples.ToArray();
    public void Clear() => _samples.Clear();

    /// <summary>
    /// The value to display: the median of the latest answers, so one slow reply does not make it jump.
    /// Null once the last three attempts went unanswered.
    /// </summary>
    public static long? Current(PingSample[] samples)
    {
        if (samples.Length >= 3 && samples[^3..].All(sample => sample.Milliseconds is null)) return null;
        var recent = samples.TakeLast(5).Where(sample => sample.Milliseconds.HasValue)
            .Select(sample => sample.Milliseconds!.Value).Order().ToArray();
        return recent.Length == 0 ? null : recent[(recent.Length - 1) / 2];
    }

    public static PingSummary Summarize(PingSample[] samples)
    {
        var successes = samples.Where(sample => sample.Milliseconds.HasValue).ToArray();
        var jitter = samples.Zip(samples.Skip(1))
            .Where(pair => pair.First.Milliseconds.HasValue && pair.Second.Milliseconds.HasValue)
            .Select(pair => (double?)Math.Abs(pair.First.Milliseconds!.Value - pair.Second.Milliseconds!.Value)).Average();
        static double? Mean(IEnumerable<PingSample> items) => items.Select(item => (double?)item.Milliseconds).Average();
        return new(samples.Length, samples.Length == 0 ? 0 : 1d - (double)successes.Length / samples.Length,
            Mean(successes), jitter, Mean(successes.Where(sample => sample.DownloadRate + sample.UploadRate < 64_000)),
            Mean(successes.Where(sample => sample.DownloadRate + sample.UploadRate >= 256_000)));
    }
}
