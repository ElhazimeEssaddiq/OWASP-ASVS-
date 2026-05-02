using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecurityNorms.Models;
using SecurityNorms.Services;

namespace SecurityNorms.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditApiController : ControllerBase
{
    private readonly AuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuditApiController(AuditService auditService, UserManager<ApplicationUser> userManager)
    {
        _auditService = auditService;
        _userManager = userManager;
    }

    public record UpdateResultRequest(int ResultId, string Status, string? Notes);

    [HttpPost("update-result")]
    public async Task<IActionResult> UpdateResult([FromBody] UpdateResultRequest req)
    {
        if (!Enum.TryParse<AuditResultStatus>(req.Status, out var status))
            return BadRequest(new { error = "Invalid status" });

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var ok = await _auditService.UpdateAuditResultAsync(req.ResultId, status, req.Notes, user.Id);
        if (!ok) return NotFound(new { error = "Result not found or not authorized" });

        return Ok(new { success = true });
    }
}
