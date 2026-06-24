using PubSub.Core.Messaging;

namespace PubSub.Tests;

public class BackgroundBrokerTests
{
    [Fact]
    public async Task Publish_eventually_delivers_every_message_to_every_subscriber()
    {
        var broker = new BackgroundBroker<string>();
        var a = new RecordingAsyncSubscriber<string>();
        var b = new RecordingAsyncSubscriber<string>();
        broker.Subscribe(a);
        broker.Subscribe(b);

        broker.Publish("one");
        broker.Publish("two");

        // DisposeAsync drains the queue, so after it every message has been delivered.
        await broker.DisposeAsync();

        Assert.Equal(new[] { "one", "two" }, a.Received);
        Assert.Equal(new[] { "one", "two" }, b.Received);
    }

    [Fact]
    public async Task Publish_returns_without_waiting_for_the_subscriber_to_finish()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gated = new GatedAsyncSubscriber<string>(release);
        var broker = new BackgroundBroker<string>();
        broker.Subscribe(gated);

        broker.Publish("x");        // must return immediately even though the subscriber will block
        await gated.Started;        // the worker has picked the message up and is now blocked

        // We got here while the subscriber is still in flight: Publish did NOT wait for it.
        Assert.False(gated.Completed);

        release.SetResult();        // let the subscriber finish
        await broker.DisposeAsync(); // drain and stop
        Assert.True(gated.Completed);
    }

    [Fact]
    public async Task A_throwing_subscriber_does_not_stop_delivery_to_others()
    {
        var healthy = new RecordingAsyncSubscriber<string>();
        var broker = new BackgroundBroker<string>();
        broker.Subscribe(new ThrowingAsyncSubscriber<string>());
        broker.Subscribe(healthy);

        broker.Publish("payload");
        await broker.DisposeAsync();

        Assert.Equal(new[] { "payload" }, healthy.Received);
    }

    [Fact]
    public async Task Subscriber_errors_are_routed_to_the_handler()
    {
        Exception? captured = null;
        var broker = new BackgroundBroker<string>(
            onSubscriberError: (_, _, ex) => captured = ex);
        broker.Subscribe(new ThrowingAsyncSubscriber<string>());

        broker.Publish("payload");
        await broker.DisposeAsync();

        Assert.IsType<InvalidOperationException>(captured);
        Assert.Equal("boom", captured!.Message);
    }

    [Fact]
    public async Task DisposeAsync_drains_all_queued_messages_before_returning()
    {
        var broker = new BackgroundBroker<int>();
        var sub = new RecordingAsyncSubscriber<int>();
        broker.Subscribe(sub);

        for (var i = 0; i < 100; i++)
            broker.Publish(i);

        await broker.DisposeAsync();

        Assert.Equal(100, sub.Received.Count);
    }

    [Fact]
    public void Subscribe_null_throws()
    {
        var broker = new BackgroundBroker<string>();
        Assert.Throws<ArgumentNullException>(() => broker.Subscribe(null!));
    }
}
