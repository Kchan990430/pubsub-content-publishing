namespace PubSub.Core.Content;

/// <summary>The transformed content delivered to subscribers (slug, HTML, word count, publish time).</summary>
public sealed record PublishedContent(
    string Id,
    string Title,
    string Slug,
    string Html,
    int WordCount,
    string Language,
    DateTimeOffset PublishedAtUtc);
