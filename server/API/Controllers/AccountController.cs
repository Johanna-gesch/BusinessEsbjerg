using System.Security.Claims;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service.DTOs;
using Service.DTOs.HolidayDTOs;
using Service.HolidayServices;
using Service.HolidayServices.Accounts;

namespace API.Controllers;

[ApiController]
public class AccountController(AccountService service, AccountOverviewService overviewService, HolidayBalanceService holidayBalanceService) : ControllerBase
{
    [Authorize]
    [HttpGet(nameof(GetAccountById))]
    public async Task<ActionResult<HolidayAccount>> GetAccountById(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var account = await service.GetAccountById(id);

        if (account.UserId != userId &&
            !User.IsInRole(nameof(UserRole.Accountant)))
            return Forbid();

        return Ok(account);
    }

    [Authorize]
    [HttpGet(nameof(GetAccountsForUser))]
    public async Task<ActionResult<ICollection<HolidayAccount>>> GetAccountsForUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        
        var accounts = await service.GetAccountsForUserAsync(userId);

        return Ok(accounts);
    }

    [Authorize(Roles = "Accountant")]
    [HttpGet(nameof(GetAccountOverview))]
    public async Task<ActionResult<List<EmployeebalanceDto>>> GetAccountOverview()
    {
        var overview = await overviewService.GetOverview(DateOnly.FromDateTime(DateTime.Today));
        return Ok(overview);
    }
    
    
    [Authorize]
    [HttpGet(nameof(GetAvailableBalance))]
    public async Task<ActionResult<decimal>> GetAvailableBalance(
        Guid accountId,
        DateOnly date)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var account = await service.GetAccountById(accountId);

        if (account == null)
            return NotFound();

        if (account.UserId != userId &&
            !User.IsInRole(nameof(UserRole.Accountant)))
            return Forbid();

        var balance = await holidayBalanceService.GetAvailableBalance(accountId, date);

        return Ok(balance);
    }

    
    [Authorize]
    [HttpGet(nameof(GetProjectedBalance))]
    public async Task<ActionResult<ProjectedBalanceDto>> GetProjectedBalance(DateOnly checkpoint)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var balance = await holidayBalanceService.GetProjectedBalanceOverview(
            userId,
            checkpoint
            );

        return Ok(balance);
    }
    
    [Authorize]
    [HttpGet(nameof(GetExpiringHolidays))]
    public async Task<ActionResult<List<ExpiringHolidayDto>>> GetExpiringHolidays()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var expiringHolidays = await holidayBalanceService.GetExpiringHolidays(
            userId,
            DateOnly.FromDateTime(DateTime.Today)
        );

        return Ok(expiringHolidays);
    }
    
    [Authorize(Roles = "Accountant")]
    [HttpGet(nameof(GetHolidayExpiryReminders))]
    public async Task<ActionResult<List<ExpiringHolidayReminderForAccountantDto>>>
        GetHolidayExpiryReminders()
    {
        var reminders = await holidayBalanceService.GetHolidayExpiryRemindersForAccountant(
            DateOnly.FromDateTime(DateTime.Today)
        );

        return Ok(reminders);
    }
}