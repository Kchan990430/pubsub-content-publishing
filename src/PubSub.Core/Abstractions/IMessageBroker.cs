namespace PubSub.Core.Abstractions;

/// <summary>Accepts messages and delivers them to subscribers. Publish is fire-and-forget.</summary>
public interface IMessageBroker<T>
{
    /// <summary>Registers a subscriber; dispose the returned token to unsubscribe.</summary>
    IDisposable Subscribe(IAsyncSubscriber<T> subscriber);

    /// <summary>Enqueues a message and returns immediately.</summary>
    void Publish(T message);
}
