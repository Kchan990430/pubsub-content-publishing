namespace PubSub.Core.Content;

/// <summary>What one subscriber did with the published content (Source = "cache"/"search"/"email").</summary>
public sealed record ActivityEntry(
    string Source,
    string ContentId,
    string Title,
    string Detail,
    DateTimeOffset AtUtc);
