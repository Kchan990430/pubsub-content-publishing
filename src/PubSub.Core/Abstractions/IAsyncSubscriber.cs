namespace PubSub.Core.Abstractions;

/// <summary>Receives messages from the broker and handles them asynchronously.</summary>
public interface IAsyncSubscriber<in T>
{
    Task OnMessageAsync(T message, CancellationToken cancellationToken);
}
