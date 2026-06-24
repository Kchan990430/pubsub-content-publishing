namespace PubSub.Core.Content;

/// <summary>The raw input: a piece of content an author has written and wants to publish.</summary>
public sealed record ContentDraft(string Id, string Title, string Body, string Language);
