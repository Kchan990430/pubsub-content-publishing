using Microsoft.AspNetCore.Mvc;

namespace PubSub.Api.Controllers;

/// <summary>A small help endpoint describing how to drive the API.</summary>
[ApiController]
public sealed class HomeController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("/")]
    public IActionResult Index()
    {
        var latencyMs = configuration.GetValue("PublishLatencyMs", 700);

        return Ok(new
        {
            message = "Async Pub/Sub — content publishing (input -> transform -> transport -> display)",
            endpoints = new[]
            {
                "POST /content/publish   { \"id\": \"...\", \"title\": \"...\", \"body\": \"...\", \"language\": \"en\" }  -> 202 Accepted instantly",
                "GET  /content/activity  -> what the subscribers did (cache, search, email) with the published content"
            },
            howToDemo = $"Each downstream step takes ~{latencyMs} ms in the background. POST a draft, GET /content/activity right away (empty), then again after a moment (the 'cache', 'search' and 'email' entries appear)."
        });
    }
}
