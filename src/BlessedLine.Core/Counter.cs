namespace BlessedLine.Core;

public enum TrafficDirection { Download, Upload, Both }
public enum CounterState { Running, Paused }
public enum QuotaPeriod { Manual, Daily, Monthly }

public sealed class Counter
{
    public const long DefaultWarningBytes = 100_000_000;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Yeni Sayaç";
    public Guid? NetworkProfileId { get; set; }
    public TrafficDirection Direction { get; set; } = TrafficDirection.Both;
    public CounterState State { get; set; } = CounterState.Running;
    public QuotaPeriod Period { get; set; } = QuotaPeriod.Manual;
    public int ResetDay { get; set; } = 1;
    public string? PeriodKey { get; set; }
    public long UsedBytes { get; set; }
    public long? LimitBytes { get; set; }
    public long WarningBeforeBytes { get; set; } = DefaultWarningBytes;
    public bool WarningDelivered { get; set; }
    public bool LimitDelivered { get; set; }
    /// <summary>Period whose early run-out warning was already given.</summary>
    public string? ForecastPeriod { get; set; }

    public CounterEvent? Add(long received, long sent)
    {
        if (State == CounterState.Paused) return null;
        var increase = Direction switch
        {
            TrafficDirection.Download => received,
            TrafficDirection.Upload => sent,
            _ => checked(received + sent)
        };
        UsedBytes = checked(UsedBytes + increase);
        return EvaluateThreshold();
    }

    public CounterEvent? EvaluateThreshold()
    {
        if (State == CounterState.Paused || LimitBytes is not > 0) return null;
        var limit = LimitBytes.Value;
        if (UsedBytes >= limit && !LimitDelivered)
        {
            LimitDelivered = true;
            WarningDelivered = true;
            return CounterEvent.Limit;
        }
        if (WarningBeforeBytes > 0 && UsedBytes < limit && UsedBytes >= limit - WarningBeforeBytes && !WarningDelivered)
        {
            WarningDelivered = true;
            return CounterEvent.Warning;
        }
        return null;
    }

    public void Extend(long bytes)
    {
        if (LimitBytes is not long current || bytes <= 0) throw new ArgumentOutOfRangeException(nameof(bytes));
        LimitBytes = checked(current + bytes);
        LimitDelivered = UsedBytes >= LimitBytes;
        WarningDelivered = LimitDelivered || (WarningBeforeBytes > 0 && UsedBytes >= LimitBytes - WarningBeforeBytes);
    }

    public void Reset()
    {
        UsedBytes = 0;
        ForecastPeriod = null;
        WarningDelivered = false;
        LimitDelivered = false;
    }

    public void SetPeriod(QuotaPeriod period, int resetDay, DateTimeOffset now)
    {
        Period = period;
        ResetDay = Math.Clamp(resetDay, 1, 31);
        PeriodKey = period == QuotaPeriod.Manual ? null : ComputePeriodKey(period, ResetDay, now);
    }

    public bool AdvancePeriod(DateTimeOffset now)
    {
        if (Period == QuotaPeriod.Manual) return false;
        var current = ComputePeriodKey(Period, ResetDay, now);
        if (string.IsNullOrEmpty(PeriodKey))
        {
            PeriodKey = current;
            return false;
        }
        // Chronological ISO date keys guarantee a clock rollback never re-opens an older period.
        if (string.CompareOrdinal(current, PeriodKey) <= 0) return false;
        PeriodKey = current;
        Reset();
        return true;
    }

    public static string ComputePeriodKey(QuotaPeriod period, int resetDay, DateTimeOffset now)
    {
        var date = DateOnly.FromDateTime(now.DateTime);
        if (period == QuotaPeriod.Daily)
            return date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        var clamped = Math.Clamp(resetDay, 1, 31);
        var currentMonthDay = Math.Min(clamped, DateTime.DaysInMonth(date.Year, date.Month));
        if (date.Day >= currentMonthDay)
            return new DateOnly(date.Year, date.Month, currentMonthDay)
                .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        var previousMonth = new DateOnly(date.Year, date.Month, 1).AddMonths(-1);
        var previousMonthDay = Math.Min(clamped, DateTime.DaysInMonth(previousMonth.Year, previousMonth.Month));
        return new DateOnly(previousMonth.Year, previousMonth.Month, previousMonthDay)
            .ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }
}

public enum CounterEvent { Warning, Limit }
