namespace PubSub.Api.Models;

/// <summary>The JSON body for POST /content/publish (the raw input draft).</summary>
public sealed record PublishContentRequest(string Id, string Title, string Body, string Language);
