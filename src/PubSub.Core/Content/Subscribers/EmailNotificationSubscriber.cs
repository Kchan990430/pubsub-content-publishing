using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PubSub.Core.Abstractions;

namespace PubSub.Core.Content.Subscribers;

/// <summary>Sends a "you're live" notification email after publish, then displays what it did.</summary>
public sealed class EmailNotificationSubscriber : IAsyncSubscriber<PublishedContent>
{
    private readonly ActivityLog _log;
    private readonly TimeSpan _latency;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;

    public EmailNotificationSubscriber(ActivityLog log, TimeSpan latency, TimeProvider? timeProvider = null, ILogger? logger = null)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _latency = latency;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logger = logger ?? NullLogger.Instance;
    }

    public async Task OnMessageAsync(PublishedContent message, CancellationToken cancellationToken)
    {
        await Task.Delay(_latency, cancellationToken);   // simulate a slow email send

        var detail = $"sent 'published' notification email for '{message.Title}'";
        _logger.LogInformation("{Activity}", detail);    // the subscriber displays the transformed data
        _log.Add(new ActivityEntry("email", message.Id, message.Title, detail, _timeProvider.GetUtcNow()));
    }
}
