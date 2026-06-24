using PubSub.Core.Content;
using PubSub.Core.Content.Subscribers;

namespace PubSub.Tests;

public class SubscriberTests
{
    private static PublishedContent Sample() => new(
        Id: "page-1",
        Title: "Welcome to the Blog",
        Slug: "welcome-to-the-blog",
        Html: "<p>Hello.</p>",
        WordCount: 5,
        Language: "en",
        PublishedAtUtc: new DateTimeOffset(2026, 6, 16, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task DeliveryCache_records_a_cache_entry()
    {
        var log = new ActivityLog();
        var when = new DateTimeOffset(2026, 6, 16, 9, 0, 1, TimeSpan.Zero);
        var subscriber = new DeliveryCacheSubscriber(log, TimeSpan.Zero, new FixedTimeProvider(when));

        await subscriber.OnMessageAsync(Sample(), CancellationToken.None);

        var entry = Assert.Single(log.GetAll());
        Assert.Equal("cache", entry.Source);
        Assert.Equal("page-1", entry.ContentId);
        Assert.Contains("welcome-to-the-blog", entry.Detail);
        Assert.Equal(when, entry.AtUtc);
    }

    [Fact]
    public async Task SearchIndex_records_an_index_entry_with_word_count()
    {
        var log = new ActivityLog();
        var subscriber = new SearchIndexSubscriber(log, TimeSpan.Zero, new FixedTimeProvider(DateTimeOffset.UnixEpoch));

        await subscriber.OnMessageAsync(Sample(), CancellationToken.None);

        var entry = Assert.Single(log.GetAll());
        Assert.Equal("search", entry.Source);
        Assert.Contains("5 words", entry.Detail);
        Assert.Contains("lang=en", entry.Detail);
    }

    [Fact]
    public async Task EmailNotification_records_a_notification_entry()
    {
        var log = new ActivityLog();
        var subscriber = new EmailNotificationSubscriber(log, TimeSpan.Zero, new FixedTimeProvider(DateTimeOffset.UnixEpoch));

        await subscriber.OnMessageAsync(Sample(), CancellationToken.None);

        var entry = Assert.Single(log.GetAll());
        Assert.Equal("email", entry.Source);
        Assert.Contains("notification email", entry.Detail);
    }
}
