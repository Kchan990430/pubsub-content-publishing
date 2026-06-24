using System.Text;
using System.Text.RegularExpressions;
using PubSub.Core.Abstractions;

namespace PubSub.Core.Content;

/// <summary>The transform: renders a ContentDraft into PublishedContent (clock injected for testability).</summary>
public sealed partial class ContentRenderer : ITransformer<ContentDraft, PublishedContent>
{
    private readonly TimeProvider _timeProvider;

    public ContentRenderer(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public PublishedContent Transform(ContentDraft input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new PublishedContent(
            Id: input.Id,
            Title: input.Title.Trim(),
            Slug: Slugify(input.Title),
            Html: RenderHtml(input.Body),
            WordCount: CountWords(input.Body),
            Language: input.Language,
            PublishedAtUtc: _timeProvider.GetUtcNow());
    }

    /// <summary>Lower-cases the title and turns runs of non-alphanumerics into single hyphens.</summary>
    internal static string Slugify(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return string.Empty;

        var lowered = title.Trim().ToLowerInvariant();
        var slug = NonAlphanumeric().Replace(lowered, "-");
        return slug.Trim('-');
    }

    /// <summary>Wraps each non-empty line of the body in a paragraph tag.</summary>
    internal static string RenderHtml(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return string.Empty;

        var sb = new StringBuilder();
        foreach (var line in body.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
                continue;

            if (sb.Length > 0)
                sb.Append('\n');
            sb.Append("<p>").Append(trimmed).Append("</p>");
        }

        return sb.ToString();
    }

    /// <summary>Counts whitespace-separated tokens.</summary>
    internal static int CountWords(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return 0;

        return body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumeric();
}
