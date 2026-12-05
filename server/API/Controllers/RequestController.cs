using System.Security.Claims;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.DTOs.RequestDTOs;
using Service.HolidayServices;

namespace API.Controllers;

public class RequestController(RequestService requestService) : ControllerBase
{
    [Authorize(Roles = nameof(UserRole.Accountant))]
    [HttpGet(nameof(GetAllRequests))]
    public async Task<ActionResult<List<HolidayRequestDto>>> GetAllRequests()
    {
        return Ok(await requestService.GetAllRequests());
    }

    [Authorize]
    [HttpGet(nameof(GetRequestsForUser))]
    public async Task<ActionResult<List<HolidayRequestDto>>> GetRequestsForUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var requests = await requestService.GetRequestsForUser(userId);
        return Ok(requests);
    }
    
    [Authorize]
    [HttpPost(nameof(CreateRequest))]
    public async Task<IActionResult> CreateRequest([FromBody] CreateRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        await requestService.CreateRequestAsync(dto, userId);

        return Ok();
    }

    [Authorize(Roles = nameof(UserRole.Accountant))]
    [HttpPut(nameof(UpdateRequestStatus))]
    public async Task<IActionResult> UpdateRequestStatus(
        Guid requestId, HolidayRequestStatus status, string? rejectionReason = null)
    {
        await requestService.UpdateRequestStatusAsync(requestId, status, rejectionReason);
        return NoContent();
    }
    
    [Authorize]
    [HttpPut(nameof(CancelRequest))]
    public async Task<IActionResult> CancelRequest(Guid requestId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        await requestService.CancelRequestAsync(requestId, userId);

        return NoContent();
    }
    
    [Authorize(Roles = nameof(UserRole.Accountant))]
    [HttpPost(nameof(CreateHolidayForUser))]
    public async Task<IActionResult> CreateHolidayForUser(
        [FromQuery] string userId,
        [FromBody] CreateRequestDto dto)
    {
        var accountantId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(accountantId))
            return Unauthorized();

        await requestService.CreateHolidayForUserAsync(
            dto,
            userId,
            accountantId);

        return Ok();
    }
}