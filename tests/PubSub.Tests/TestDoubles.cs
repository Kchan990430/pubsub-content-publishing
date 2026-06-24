using PubSub.Core.Abstractions;

namespace PubSub.Tests;

/// <summary>A clock that always returns a fixed instant, for deterministic tests.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;
    public FixedTimeProvider(DateTimeOffset now) => _now = now;
    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>Records every message it receives (thread-safe, since the worker runs on another thread).</summary>
internal sealed class RecordingAsyncSubscriber<T> : IAsyncSubscriber<T>
{
    private readonly List<T> _received = new();
    private readonly object _lock = new();

    public IReadOnlyList<T> Received
    {
        get { lock (_lock) { return _received.ToList(); } }
    }

    public Task OnMessageAsync(T message, CancellationToken cancellationToken)
    {
        lock (_lock) { _received.Add(message); }
        return Task.CompletedTask;
    }
}

/// <summary>Always throws, to prove the broker isolates subscriber failures.</summary>
internal sealed class ThrowingAsyncSubscriber<T> : IAsyncSubscriber<T>
{
    public Task OnMessageAsync(T message, CancellationToken cancellationToken)
        => throw new InvalidOperationException("boom");
}

/// <summary>
/// Signals when it has started processing, then blocks until released. Lets a test
/// prove that Publish returns BEFORE the subscriber finishes (i.e. it is non-blocking).
/// </summary>
internal sealed class GatedAsyncSubscriber<T> : IAsyncSubscriber<T>
{
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release;

    public GatedAsyncSubscriber(TaskCompletionSource release) => _release = release;

    /// <summary>Completes once the worker has begun handling a message.</summary>
    public Task Started => _started.Task;

    /// <summary>True only after the subscriber has been released and finished.</summary>
    public bool Completed { get; private set; }

    public async Task OnMessageAsync(T message, CancellationToken cancellationToken)
    {
        _started.TrySetResult();
        await _release.Task;
        Completed = true;
    }
}
