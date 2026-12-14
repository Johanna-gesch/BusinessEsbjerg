using System.Diagnostics;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.WorkSchedule;
using Infra.Repositories.Interfaces;
using Microsoft.Extensions.Logging;
using Service.DTOs.HolidayDTOs;
using ValidationException = Infra.ValidationException;

namespace Service.HolidayServices.Earnings;

/**
 * This class calculates and records earned holiday hours.
 */
public class EarningService(
    EarningCalculator earningCalculator,
    IEarningRepo earningRepo,
    IAccountRepo accountRepo,
    IUserRepo userRepo,
    IWorkScheduleRepo workScheduleRepo,
    ILogger<EarningService> logger
)
{
    
    public async Task SaveMissingMonthlyEarnings(
        string userId,
        DateOnly monthStart,
        DateOnly monthEnd)
    {
        if (monthStart.Day != 1)
        {
            throw new ArgumentException(
                "MonthStart must be the first day of the month."
            );
        }

        var accounts = await accountRepo.GetUserAccountsAsync(userId);
        var schedules = await workScheduleRepo.GetHistoryForUser(userId);

        var accountIds = accounts.Select(a => a.Id).ToList();

        var existingRecords = await earningRepo.GetExistingEarnings(
            accountIds,
            monthStart,
            monthEnd);

        var existingEarnings = existingRecords
            .Select(e => (e.HolidayAccountId, e.EarnedDate))
            .ToHashSet();

        await ProcessMonthlyEarningsForUser(
            userId,
            monthStart,
            monthEnd,
            accounts,
            schedules,
            existingEarnings);
    }

    // Processes earnings using already retrieved accounts and schedules.
    private async Task ProcessMonthlyEarningsForUser(
        string userId,
        DateOnly monthStart,
        DateOnly monthEnd,
        ICollection<HolidayAccount> accounts,
        List<WorkScheduleHistory> schedules,
        HashSet<(Guid AccountId, DateOnly EarnedDate)> existingEarnings)
    {
        var week1_5 = accounts.SingleOrDefault(
            a => a.Type == HolidayType.Week1_5
        ) ?? throw new ValidationException("Week1_5 account not found");

        var week6 = accounts.SingleOrDefault(
            a => a.Type == HolidayType.Week6
        ) ?? throw new ValidationException("Week6 account not found");

        if (schedules.Count == 0)
        {
            throw new ValidationException(
                "No work schedule history found"
            );
        }

        var result = earningCalculator.CalculateMonthlyEarnings(
            schedules,
            monthStart,
            monthEnd
        );

        var earningsToSave = new List<HolidayEarning>();

        // Week 1-5
        if (!existingEarnings.Contains((week1_5.Id, monthStart)))
        {
            earningsToSave.Add(new HolidayEarning
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                HolidayAccountId = week1_5.Id,
                EarnedDate = monthStart,
                EarnedDays = result.Week1_5Days,
                EarnedHours = result.Week1_5Hours,
                ExpiryDate = CalculateWeek1_5ExpiryDate(monthStart)
            });
        }

        // Week 6
        if (!existingEarnings.Contains((week6.Id, monthStart)))
        {
            earningsToSave.Add(new HolidayEarning
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                HolidayAccountId = week6.Id,
                EarnedDate = monthStart,
                EarnedDays = result.Week6Days,
                EarnedHours = result.Week6Hours,
                ExpiryDate = CalculateWeek6ExpiryDate(monthStart)
            });
        }

        // Save all missing earnings together.
        if (earningsToSave.Count > 0)
        {
            await earningRepo.SaveEarningsTransaction(earningsToSave);

            foreach (var earning in earningsToSave)
            {
                existingEarnings.Add((earning.HolidayAccountId, earning.EarnedDate));
            }
        }
    }
    
    
    private async Task ProcessMonthlyEarningsForSingleUser(
        string userId,
        DateOnly lastCompletedMonth,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var memoryBefore = GC.GetTotalMemory(false);
        var workingSetBefore = GetWorkingSetBytes();

        var accountCount = 0;
        var scheduleCount = 0;
        var earningCount = 0;

        logger.LogInformation(
            "[EARNINGS] Starting user {UserId}. " +
            "Managed memory: {ManagedMemoryMB:F2} MB, " +
            "Working set: {WorkingSetMB:F2} MB",
            userId,
            memoryBefore / 1024d / 1024d,
            workingSetBefore / 1024d / 1024d
        );

        try
        {
            // Load only this user's data.
            var accounts = await accountRepo.GetUserAccountsAsync(userId);
            accountCount = accounts.Count;

            cancellationToken.ThrowIfCancellationRequested();

            var schedules = await workScheduleRepo.GetHistoryForUser(userId);
            scheduleCount = schedules.Count;

            if (schedules.Count == 0)
            {
                logger.LogInformation(
                    "[EARNINGS] Skipping user {UserId}: no schedules found.",
                    userId
                );

                return;
            }

            // Start with the month of the user's first work schedule.
            var firstScheduleDate = schedules.Min(s => s.EffectiveFrom);

            var firstMonth = new DateOnly(
                firstScheduleDate.Year,
                firstScheduleDate.Month,
                1
            );

            var accountIds = accounts
                .Select(account => account.Id)
                .ToList();

            cancellationToken.ThrowIfCancellationRequested();

            var existingRecords = accountIds.Count == 0
                ? new List<HolidayEarning>()
                : await earningRepo.GetExistingEarnings(
                    accountIds,
                    firstMonth,
                    lastCompletedMonth
                );

            earningCount = existingRecords.Count;

            var existingEarnings = existingRecords
                .Select(e => (e.HolidayAccountId, e.EarnedDate))
                .ToHashSet();

            logger.LogInformation(
                "[EARNINGS] Loaded data for user {UserId}. " +
                "Accounts: {AccountCount}, " +
                "Schedules: {ScheduleCount}, " +
                "Existing earnings: {EarningCount}",
                userId,
                accountCount,
                scheduleCount,
                earningCount
            );

            // Process missing earnings month by month.
            var monthStart = firstMonth;

            while (monthStart <= lastCompletedMonth)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                await ProcessMonthlyEarningsForUser(
                    userId,
                    monthStart,
                    monthEnd,
                    accounts,
                    schedules,
                    existingEarnings
                );

                monthStart = monthStart.AddMonths(1);
            }
        }
        finally
        {
            var memoryAfter = GC.GetTotalMemory(false);
            var workingSetAfter = GetWorkingSetBytes();

            logger.LogInformation(
                "[EARNINGS] Finished user {UserId}. " +
                "Loaded: {AccountCount} accounts, " +
                "{ScheduleCount} schedules, " +
                "{EarningCount} existing earnings. " +
                "Managed memory: {ManagedBeforeMB:F2} MB -> " +
                "{ManagedAfterMB:F2} MB. " +
                "Working set: {WorkingSetBeforeMB:F2} MB -> " +
                "{WorkingSetAfterMB:F2} MB.",
                userId,
                accountCount,
                scheduleCount,
                earningCount,
                memoryBefore / 1024d / 1024d,
                memoryAfter / 1024d / 1024d,
                workingSetBefore / 1024d / 1024d,
                workingSetAfter / 1024d / 1024d
            );
        }
    }


    public async Task ProcessMonthlyEarnings(
        CancellationToken cancellationToken = default)
    {
        var users = await userRepo.GetAll();

        var today = DateOnly.FromDateTime(DateTime.Today);

        // The current month is not completed yet.
        var lastCompletedMonth = new DateOnly(
            today.Year,
            today.Month,
            1
        ).AddMonths(-1);

        logger.LogInformation(
            "Starting monthly earnings processing for {UserCount} users.",
            users.Count
        );

        foreach (var user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await ProcessMonthlyEarningsForSingleUser(
                user.UserId,
                lastCompletedMonth,
                cancellationToken
            );
        }

        logger.LogInformation(
            "Monthly earnings processing completed."
        );
    }
    
    public async Task<UserEarningsDto> GetEarningsByUser(string userId)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var today = DateOnly.FromDateTime(DateTime.Today);

        var result = new UserEarningsDto();

        foreach (var account in accounts)
        {
            var earnings = await earningRepo.GetEarningsByUserAndAccount(
                userId,
                account.Id
            );

            var availableEarnings = earnings.Where(e =>
                e.EarnedDate <= today &&
                e.ExpiryDate >= today
            );

            if (account.Type == HolidayType.Week1_5)
            {
                result.AvailableWeek1_5Days = availableEarnings.Sum(e => e.EarnedDays);
                result.AvailableWeek1_5Hours = availableEarnings.Sum(e => e.EarnedHours);
            }
            else if (account.Type == HolidayType.Week6)
            {

                // Week6-optjening er først tilgængelig
                // fra 1. maj året efter optjeningsåret.
                availableEarnings = availableEarnings.Where(e =>
                    today >= new DateOnly(e.EarnedDate.Year + 1, 5, 1)
                );

                result.AvailableWeek6Days = availableEarnings.Sum(e => e.EarnedDays);
                result.AvailableWeek6Hours = availableEarnings.Sum(e => e.EarnedHours);
            }
        }

        return result;
    }

    private DateOnly CalculateWeek1_5ExpiryDate(DateOnly earnedDate)
    {
        int expiryYear = earnedDate.Month >= 9
            ? earnedDate.Year + 2
            : earnedDate.Year + 1;

        return new DateOnly(expiryYear, 12, 31);
    }

    private DateOnly CalculateWeek6ExpiryDate(DateOnly earnedDate)
    {
        return new DateOnly(earnedDate.Year + 2, 4, 30);
    }
    
    public async Task<decimal> CalculateProjectedEarnings(
    string userId,
    Guid accountId,
    DateOnly checkpoint)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var account = accounts.SingleOrDefault(a => a.Id == accountId)
                      ?? throw new ValidationException("Holiday account not found.");

        var schedules = await workScheduleRepo.GetHistoryForUser(userId);

        if (schedules.Count == 0)
            throw new ValidationException("No work schedule history found.");

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Actual earnings before the current month are already
        // included in the employee's actual balance.
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        if (checkpoint < monthStart)
            return 0;

        // Find the last completed month on or before the checkpoint.
        var lastCompletedMonth = new DateOnly(
            checkpoint.Year,
            checkpoint.Month,
            1
        );

        if (checkpoint < lastCompletedMonth.AddMonths(1).AddDays(-1))
            lastCompletedMonth = lastCompletedMonth.AddMonths(-1);

        if (lastCompletedMonth < monthStart)
            return 0;

        // Retrieve all existing earnings in one database query.
        var existingRecords = await earningRepo.GetExistingEarnings(
            new List<Guid> { accountId },
            monthStart,
            lastCompletedMonth
        );
        
        var existingEarnedDates = existingRecords
            .Select(e => e.EarnedDate)
            .ToHashSet();

        decimal projectedHours = 0;

        // Only project completed months.
        while (monthStart <= lastCompletedMonth)
        {
            // Do not project earnings that have already been recorded.
            if (!existingEarnedDates.Contains(monthStart))
            {
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                var result = earningCalculator.CalculateMonthlyEarnings(
                    schedules,
                    monthStart,
                    monthEnd
                );

                decimal earnedHours = account.Type switch
                {
                    HolidayType.Week1_5 => result.Week1_5Hours,
                    HolidayType.Week6 => result.Week6Hours,
                    _ => throw new ValidationException("Invalid holiday account type.")
                };

                var expiryDate = account.Type switch
                {
                    HolidayType.Week1_5 => CalculateWeek1_5ExpiryDate(monthStart),
                    HolidayType.Week6 => CalculateWeek6ExpiryDate(monthStart),
                    _ => throw new ValidationException("Invalid holiday account type.")
                };

                // Only include earnings that are usable and not expired
                // on the checkpoint date.
                bool availableOnCheckpoint =
                    expiryDate >= checkpoint &&
                    (account.Type != HolidayType.Week6 ||
                     checkpoint >= new DateOnly(monthStart.Year + 1, 5, 1));

                if (availableOnCheckpoint)
                    projectedHours += earnedHours;
            }

            monthStart = monthStart.AddMonths(1);
        }

        return decimal.Round(projectedHours, 2);
    }
    
    private static long GetWorkingSetBytes()
    {
        using var process = Process.GetCurrentProcess();
        return process.WorkingSet64;
    }
}