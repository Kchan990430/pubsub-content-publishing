using PubSub.Core.Content;
using PubSub.Core.Content.Subscribers;
using PubSub.Core.Messaging;

namespace PubSub.Tests;

/// <summary>
/// Exercises the whole publish pipeline (minus HTTP): render a draft, publish the
/// result, and confirm the SET of subscribers each displayed the TRANSFORMED content.
/// </summary>
public class PipelineEndToEndTests
{
    [Fact]
    public async Task Draft_is_rendered_published_and_fanned_out_to_all_subscribers()
    {
        var log = new ActivityLog();
        var renderer = new ContentRenderer(new FixedTimeProvider(DateTimeOffset.UnixEpoch));

        await using var broker = new BackgroundBroker<PublishedContent>();
        broker.Subscribe(new DeliveryCacheSubscriber(log, TimeSpan.Zero));
        broker.Subscribe(new SearchIndexSubscriber(log, TimeSpan.Zero));
        broker.Subscribe(new EmailNotificationSubscriber(log, TimeSpan.Zero));

        // 1. input -> 2. transform -> 3. publish (transport)
        var published = renderer.Transform(new ContentDraft("page-1", "Welcome to the Blog", "Hello world.", "en"));
        broker.Publish(published);

        await broker.DisposeAsync();   // drain the background worker

        // 4. all three subscribers displayed the published content
        var sources = log.GetAll().Select(e => e.Source).ToHashSet();
        Assert.Equal(3, log.Count);
        Assert.Contains("cache", sources);
        Assert.Contains("search", sources);
        Assert.Contains("email", sources);
        Assert.All(log.GetAll(), e => Assert.Equal("page-1", e.ContentId));
    }
}
