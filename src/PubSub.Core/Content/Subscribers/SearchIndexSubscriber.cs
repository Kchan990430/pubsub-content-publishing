using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PubSub.Core.Abstractions;

namespace PubSub.Core.Content.Subscribers;

/// <summary>Reindexes the published content in the search service, then displays what it did.</summary>
public sealed class SearchIndexSubscriber : IAsyncSubscriber<PublishedContent>
{
    private readonly ActivityLog _log;
    private readonly TimeSpan _latency;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;

    public SearchIndexSubscriber(ActivityLog log, TimeSpan latency, TimeProvider? timeProvider = null, ILogger? logger = null)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _latency = latency;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger ?? NullLogger.Instance;
    }

    public async Task OnMessageAsync(PublishedContent message, CancellationToken cancellationToken)
    {
        await Task.Delay(_latency, cancellationToken);   // simulate reindexing

        var detail = $"indexed '{message.Title}' ({message.WordCount} words, lang={message.Language})";
        _logger.LogInformation("{Activity}", detail);    // the subscriber displays the transformed data
        _log.Add(new ActivityEntry("search", message.Id, message.Title, detail, _timeProvider.GetUtcNow()));
    }
}
