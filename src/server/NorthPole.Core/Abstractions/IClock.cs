namespace NorthPole.Core.Abstractions;

/// <summary>Time source, abstracted so game timers can be tested deterministically.</summary>
public interface IClock
{
    DateTimeOffset Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}
