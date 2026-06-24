using PubSub.Core.Content;

namespace PubSub.Tests;

public class ContentRendererTests
{
    [Theory]
    [InlineData("Welcome to the Blog", "welcome-to-the-blog")]
    [InlineData("What is Pub/Sub?", "what-is-pub-sub")]
    [InlineData("  Trim & Punctuate!! ", "trim-punctuate")]
    public void Slugify_produces_url_friendly_slug(string title, string expected)
    {
        Assert.Equal(expected, ContentRenderer.Slugify(title));
    }

    [Fact]
    public void RenderHtml_wraps_each_non_empty_line_in_a_paragraph()
    {
        var html = ContentRenderer.RenderHtml("First line.\n\nSecond line.");
        Assert.Equal("<p>First line.</p>\n<p>Second line.</p>", html);
    }

    [Theory]
    [InlineData("one two three", 3)]
    [InlineData("  spaced   out  words ", 3)]
    [InlineData("", 0)]
    public void CountWords_counts_whitespace_separated_tokens(string body, int expected)
    {
        Assert.Equal(expected, ContentRenderer.CountWords(body));
    }

    [Fact]
    public void Transform_enriches_draft_and_stamps_injected_time()
    {
        var when = new DateTimeOffset(2026, 6, 16, 9, 0, 0, TimeSpan.Zero);
        var renderer = new ContentRenderer(new FixedTimeProvider(when));

        var result = renderer.Transform(
            new ContentDraft("page-1", "Hello World", "A body with five plain words.", "en"));

        Assert.Equal("page-1", result.Id);
        Assert.Equal("hello-world", result.Slug);
        Assert.Equal("<p>A body with five plain words.</p>", result.Html);
        Assert.Equal(6, result.WordCount);
        Assert.Equal("en", result.Language);
        Assert.Equal(when, result.PublishedAtUtc);
    }

    [Fact]
    public void Transform_null_input_throws()
    {
        var renderer = new ContentRenderer();
        Assert.Throws<ArgumentNullException>(() => renderer.Transform(null!));
    }
}
