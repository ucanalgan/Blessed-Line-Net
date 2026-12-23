namespace BlessedLine.Desktop.Island;

/// <summary>
/// A damped spring solved exactly for each step. It keeps its velocity when the target changes,
/// so a panel that is clicked while it is still moving turns around instead of jumping.
/// </summary>
internal struct Spring(double frequency, double damping, double value = 0)
{
    internal double Frequency = frequency, Damping = damping;
    internal double Value = value, Velocity, Target = value;

    internal readonly bool Settled(double tolerance) =>
        Math.Abs(Value - Target) < tolerance && Math.Abs(Velocity) < tolerance * 12;

    internal void Step(double seconds)
    {
        var speed = 2 * Math.PI * Frequency;
        var offset = Value - Target;
        if (Damping < 1)
        {
            var decay = Damping * speed;
            var wave = speed * Math.Sqrt(1 - Damping * Damping);
            var (sin, cos) = Math.SinCos(wave * seconds);
            var fade = Math.Exp(-decay * seconds);
            Value = Target + fade * (offset * cos + (Velocity + decay * offset) / wave * sin);
            Velocity = fade * (Velocity * cos - (decay * Velocity + speed * speed * offset) / wave * sin);
        }
        else
        {
            var pull = Velocity + speed * offset;
            var fade = Math.Exp(-speed * seconds);
            Value = Target + (offset + pull * seconds) * fade;
            Velocity = (Velocity - speed * pull * seconds) * fade;
        }
    }

    internal void Snap() => (Value, Velocity) = (Target, 0);
}
