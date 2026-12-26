// A damped spring for the capsule's shape (the Linux version's SpringAnimation): a little
// overshoot, settles fast. Springs tick on WPF's render loop only while they move, so a
// resting island costs nothing.
using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace Ostrov.Core;

public sealed class Spring
{
    public double Value { get; private set; }
    public double Velocity { get; private set; }
    public double Target { get; private set; }
    public double Stiffness { get; init; } = 320;      // k
    public double Damping { get; init; } = 25;         // c: 2*sqrt(k) is critical; less overshoots
    public double Epsilon { get; init; } = 0.05;
    public event Action? Moved;

    public Spring(double start = 0) { Value = Target = start; }

    public void Snap(double v)
    {
        Value = Target = v;
        Velocity = 0;
        Animator.Remove(this);
        Moved?.Invoke();
    }

    public void To(double target)
    {
        if (Math.Abs(target - Target) < 1e-9 && !Animator.IsActive(this) && Math.Abs(Value - target) < Epsilon) return;
        Target = target;
        Animator.Add(this);
    }

    /// <returns>true when settled</returns>
    internal bool Step(double dt)
    {
        // semi-implicit Euler in small steps: stable for any frame time
        const double h = 1.0 / 240;
        for (double t = 0; t < dt; t += h)
        {
            var step = Math.Min(h, dt - t);
            var a = -Stiffness * (Value - Target) - Damping * Velocity;
            Velocity += a * step;
            Value += Velocity * step;
        }
        var done = Math.Abs(Value - Target) < Epsilon && Math.Abs(Velocity) < Epsilon * 10;
        if (done) { Value = Target; Velocity = 0; }
        Moved?.Invoke();
        return done;
    }
}

internal static class Animator
{
    static readonly HashSet<Spring> Active = new();
    static TimeSpan last = TimeSpan.Zero;
    static bool hooked;

    public static bool IsActive(Spring s) => Active.Contains(s);

    public static void Add(Spring s)
    {
        Active.Add(s);
        if (!hooked) { hooked = true; last = TimeSpan.Zero; CompositionTarget.Rendering += Tick; }
    }

    public static void Remove(Spring s) => Active.Remove(s);

    static void Tick(object? sender, EventArgs e)
    {
        var now = e is RenderingEventArgs r ? r.RenderingTime : TimeSpan.FromTicks(DateTime.Now.Ticks);
        if (now == last) return;                       // WPF can raise Rendering twice per frame
        var dt = last == TimeSpan.Zero ? 1.0 / 60 : Math.Min((now - last).TotalSeconds, 0.05);
        last = now;
        foreach (var s in new List<Spring>(Active))
            if (s.Step(dt)) Active.Remove(s);
        if (Active.Count == 0) { CompositionTarget.Rendering -= Tick; hooked = false; }
    }
}
