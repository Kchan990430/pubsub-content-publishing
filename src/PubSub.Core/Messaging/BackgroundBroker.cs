using System.Threading.Channels;
using PubSub.Core.Abstractions;

namespace PubSub.Core.Messaging;

/// <summary>
/// Asynchronous, in-process pub/sub broker: <see cref="Publish"/> enqueues and returns;
/// a single background worker drains the queue and delivers to subscribers.
/// </summary>
public sealed class BackgroundBroker<T> : IMessageBroker<T>, IAsyncDisposable
{
    private readonly Channel<T> _queue = Channel.CreateUnbounded<T>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false,
    });

    private readonly List<IAsyncSubscriber<T>> _subscribers = new();
    private readonly object _gate = new();
    private readonly CancellationTokenSource _stopping = new();
    private readonly Action<IAsyncSubscriber<T>, T, Exception>? _onSubscriberError;
    private readonly Task _consumer;

    public BackgroundBroker(Action<IAsyncSubscriber<T>, T, Exception>? onSubscriberError = null)
    {
        _onSubscriberError = onSubscriberError;
        _consumer = Task.Run(ConsumeAsync);
    }

    public IDisposable Subscribe(IAsyncSubscriber<T> subscriber)
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        lock (_gate)
        {
            _subscribers.Add(subscriber);
        }

        return new Subscription(this, subscriber);
    }

    public void Publish(T message)
    {
        if (!_queue.Writer.TryWrite(message))   // instant, non-blocking
            throw new InvalidOperationException("Cannot publish: the broker is shutting down.");
    }

    private async Task ConsumeAsync()
    {
        try
        {
            await foreach (var message in _queue.Reader.ReadAllAsync(_stopping.Token))
            {
                // Snapshot so the list can change during delivery.
                IAsyncSubscriber<T>[] current;
                lock (_gate)
                {
                    current = _subscribers.ToArray();
                }

                foreach (var subscriber in current)
                {
                    try
                    {
                        await subscriber.OnMessageAsync(message, _stopping.Token);
                    }
                    catch (Exception ex)
                    {
                        // Isolate failures: one subscriber must not stop the others.
                        _onSubscriberError?.Invoke(subscriber, message, ex);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void Unsubscribe(IAsyncSubscriber<T> subscriber)
    {
        lock (_gate)
        {
            _subscribers.Remove(subscriber);
        }
    }

    /// <summary>Graceful shutdown: stop accepting messages, drain the queue, then exit.</summary>
    public async ValueTask DisposeAsync()
    {
        _queue.Writer.TryComplete();
        try
        {
            await _consumer;
        }
        catch (OperationCanceledException)
        {
        }
        _stopping.Dispose();
    }

    private sealed class Subscription : IDisposable
    {
        private readonly BackgroundBroker<T> _broker;
        private readonly IAsyncSubscriber<T> _subscriber;
        private bool _disposed;

        public Subscription(BackgroundBroker<T> broker, IAsyncSubscriber<T> subscriber)
        {
            _broker = broker;
            _subscriber = subscriber;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _broker.Unsubscribe(_subscriber);
        }
    }
}
