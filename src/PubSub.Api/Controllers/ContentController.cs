using Microsoft.AspNetCore.Mvc;
using PubSub.Api.Models;
using PubSub.Core.Abstractions;
using PubSub.Core.Content;

namespace PubSub.Api.Controllers;

/// <summary>HTTP entry point: POST /content/publish (render + publish), GET /content/activity (display).</summary>
[ApiController]
[Route("content")]
public sealed class ContentController(
    ITransformer<ContentDraft, PublishedContent> renderer,
    IMessageBroker<PublishedContent> broker,
    ActivityLog activityLog,
    TimeProvider time,
    ILogger<ContentController> logger) : ControllerBase
{
    /// <summary>Input -> transform -> publish. Returns 202 immediately; subscribers run in the background.</summary>
    [HttpPost("publish")]
    public IActionResult Publish([FromBody] PublishContentRequest request)
    {
        var published = renderer.Transform(new ContentDraft(request.Id, request.Title, request.Body, request.Language));

        broker.Publish(published);
        logger.LogInformation("Published '{Title}' ({Slug}) -> 202 returned; subscribers run in background",
            published.Title, published.Slug);

        return Accepted(new   // 202 = accepted, processed asynchronously
        {
            status = "publishing",
            id = published.Id,
            slug = published.Slug,
            acceptedAtUtc = time.GetUtcNow(),
            note = "Returned immediately — cache, search and the notification email run in the background."
        });
    }

    /// <summary>4. Display: what each subscriber did with the published content.</summary>
    [HttpGet("activity")]
    public IActionResult GetActivity()
    {
        var count = activityLog.Count;
        var activity = activityLog.GetAll();

        return Ok(new {
            count,
            activity
        });
    }
}
