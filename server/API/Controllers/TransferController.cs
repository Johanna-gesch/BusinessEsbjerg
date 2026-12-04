using System.Security.Claims;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.DTOs.TransferDTOs;
using Service.HolidayServices;

namespace API.Controllers;

public class TransferController (TransferService transferService) : ControllerBase
{
    [Authorize]
    [HttpGet(nameof(GetTransferOption))]
    public async Task<ActionResult<TransferOptionDto>> GetTransferOption()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var option = await transferService.GetOption(userId, today);

        return Ok(option);
    }

    [Authorize]
    [HttpPost(nameof(CreateTransferRequest))]
    public async Task<IActionResult> CreateTransferRequest(
        [FromBody] CreateTransferRequestDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var today = DateOnly.FromDateTime(DateTime.Today);

        await transferService.Create(userId, dto.Days, today);

        return Ok();
    }

    [Authorize]
    [HttpGet(nameof(GetTransferRequestsForUser))]
    public async Task<ActionResult<List<TransferRequestDto>>> GetTransferRequestsForUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var requests = await transferService.GetForUser(userId);

        return Ok(requests);
    }

    [Authorize(Roles = nameof(UserRole.Accountant))]
    [HttpGet(nameof(GetAllTransferRequests))]
    public async Task<ActionResult<List<TransferRequestDto>>> GetAllTransferRequests()
    {
        var requests = await transferService.GetAll();

        return Ok(requests);
    }

    [Authorize(Roles = nameof(UserRole.Accountant))]
    [HttpPut(nameof(UpdateTransferRequestStatus))]
    public async Task<IActionResult> UpdateTransferRequestStatus(
        Guid requestId,
        HolidayRequestStatus status,
        string? rejectionReason = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        await transferService.UpdateStatus(
            requestId,
            status,
            today,
            rejectionReason);

        return NoContent();
    }
}