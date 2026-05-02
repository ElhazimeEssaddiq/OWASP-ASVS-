using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatbotController : ControllerBase
{
    private readonly GeminiChatService _gemini;

    public ChatbotController(GeminiChatService gemini)
    {
        _gemini = gemini;
    }

    public record AskRequest(string Message);

    [HttpPost("ask")]
    public async Task<IActionResult> Ask([FromBody] AskRequest req, CancellationToken ct)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.Message))
            return BadRequest(new { error = "Message is required" });

        if (req.Message.Length > 2000)
            return BadRequest(new { error = "Message too long (max 2000 chars)" });

        var reply = await _gemini.AskAsync(req.Message, ct);
        return Ok(new { reply });
    }
}
