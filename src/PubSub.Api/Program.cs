using PubSub.Core.Abstractions;
using PubSub.Core.Content;
using PubSub.Core.Content.Subscribers;
using PubSub.Core.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5080");

// Timestamped console logs so the async timeline is visible.
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss.fff ";
});
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", LogLevel.Information);   // keep the "Now listening" banner

// Per-step background latency; override with PublishLatencyMs.
var latency = TimeSpan.FromMilliseconds(builder.Configuration.GetValue("PublishLatencyMs", 700));

builder.Services.AddControllers();

// Wire the pipeline.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITransformer<ContentDraft, PublishedContent>, ContentRenderer>();   // transform
builder.Services.AddSingleton<ActivityLog>();                                                     // display target

// Transport: singleton broker; DI disposes it (draining the queue) on shutdown.
builder.Services.AddSingleton<BackgroundBroker<PublishedContent>>(sp =>
{
    var log = sp.GetRequiredService<ActivityLog>();
    var time = sp.GetRequiredService<TimeProvider>();
    var lf = sp.GetRequiredService<ILoggerFactory>();

    var broker = new BackgroundBroker<PublishedContent>(
        onSubscriberError: (_, content, ex) =>
            lf.CreateLogger("broker").LogError(ex, "Subscriber failed for {Id}", content.Id));

    // The set of subscribers — each logs (displays) what it did with the published content.
    broker.Subscribe(new DeliveryCacheSubscriber(log, latency, time, lf.CreateLogger("cache")));
    broker.Subscribe(new SearchIndexSubscriber(log, latency, time, lf.CreateLogger("search")));
    broker.Subscribe(new EmailNotificationSubscriber(log, latency, time, lf.CreateLogger("email")));
    return broker;
});
builder.Services.AddSingleton<IMessageBroker<PublishedContent>>(
    sp => sp.GetRequiredService<BackgroundBroker<PublishedContent>>());

var app = builder.Build();

app.MapControllers();

app.Run();
