using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.DTOs.HolidayDTOs;
using Service.HolidayServices.Earnings;

namespace API.Controllers;

public class EarningController(EarningService service) : ControllerBase
{
    [Authorize]
    [HttpGet(nameof(GetEarningsForUser))]
    public async Task<ActionResult<UserEarningsDto>> GetEarningsForUser(
        string? userId = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(currentUserId))
            return Unauthorized();

        // Default to the authenticated user's ID
        userId ??= currentUserId;

        // Only accountants can access another user's earnings
        if (userId != currentUserId &&
            !User.IsInRole("Accountant"))
            return Forbid();

        return Ok(await service.GetEarningsByUser(userId));
    }
}