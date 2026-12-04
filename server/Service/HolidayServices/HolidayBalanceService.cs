using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;
using Service.DTOs.HolidayDTOs;
using Service.HolidayServices.Earnings;

namespace Service.HolidayServices;

/**
 * This class is responsible for calculating an employee's available holiday hours.
 */
public class HolidayBalanceService(
    IEarningRepo earningRepo,
    ITransactionRepo transactionRepo,
    IAccountRepo accountRepo,
    WorkScheduleService workScheduleService,
    EarningService earningService,
    IUserRepo userRepo,
    IRequestRepo requestRepo)
{
    /*
     * This retrieves the account, its earnings and its transactions.
     * It then calculates the remaining hours for each eligible earning.
     * It uses the account's holiday earnings,
     * transactions linked to those earnings,
     * earning dates and expiry dates,
     * and the availability rule for week 6.
     */
    public async Task<decimal> GetAvailableBalance(
        Guid accountId,
        DateOnly date)
    {
        if (accountId == Guid.Empty)
            throw new ValidationException("Account id is required.");

        var account = await accountRepo.GetByIdAsync(accountId)
                      ?? throw new NotFoundException("Holiday account not found.");

        return await CalculateBalance(account, date, includeUsedTransactions: true, includeFutureReservations: true);
    }
    
    /*
     * This retrieves both accounts belong to an employee and calculates
     * their balances separately.
     * It returns the result as a DTO.
     */
    public async Task<UserHolidayBalanceDto> GetUserBalance(
        string userId,
        DateOnly date)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var result = new UserHolidayBalanceDto();

        foreach (var account in accounts)
        {
            var balance = await GetAvailableBalance(account.Id, date);

            switch (account.Type)
            {
                case HolidayType.Week1_5:
                    result.Week1_5Hours = balance;
                    break;

                case HolidayType.Week6:
                    result.Week6Hours = balance;
                    break;
            }
        }

        return result;
    }

    /**
     * This method decides which earnings are eligible. 
     */
    private async Task<decimal> CalculateBalance(
        HolidayAccount account,
        DateOnly date,
        bool includeUsedTransactions,
        bool includeFutureReservations,
        bool excludeRequestTransactions = false)
    {
        var earnings = await earningRepo.GetEarningsByUserAndAccount(account.UserId, account.Id);

        var transactions = await transactionRepo.GetByAccount(account.Id);

        decimal balance = 0;

        foreach (var earning in earnings)
        {
            // The earning must have been earned by the requested date
            // and must not have expired.
            if (earning.EarnedDate > date || earning.ExpiryDate < date)
                continue;

            // Week 6 earnings become available on May 1 in the year
            // after they were earned.
            if (account.Type == HolidayType.Week6 && date < new DateOnly(earning.EarnedDate.Year + 1, 5, 1))
            {
                continue;
            }

            balance += CalculateRemainingHours(earning, transactions, date, includeUsedTransactions,
                includeFutureReservations, excludeRequestTransactions);
        }

        return decimal.Round(balance, 2);
    }

    /*
     * This method calculates the remaining hours by adding the transactions
     * to the earnings. If you have a transaction that used 10 hours, that will be
     * subtracted from the earnings.
     */
    private decimal CalculateRemainingHours(
        HolidayEarning earning,
        List<HolidayTransaction> transactions,
        DateOnly date,
        bool includeUsedTransactions,
        bool includeFutureReservations,
        bool excludeRequestTransactions = false)
    {
        var relatedTransactions = transactions.Where(t =>
            t.HolidayEarningId == earning.Id &&
            t.TransactionType != HolidayTransactionType.Earned &&
            (!excludeRequestTransactions || t.HolidayRequestId == null) &&
            (t.TransactionType == HolidayTransactionType.Reserved
                ? includeFutureReservations || t.TransactionDate <= date
                : t.TransactionDate <= date) &&
            (includeUsedTransactions ||
             t.TransactionType != HolidayTransactionType.Used));

        var transactionHours = relatedTransactions.Sum(t => t.AmountHours);

        return earning.EarnedHours + transactionHours;
    }

    /*
     * This method determines which individual earnings should cover an approved holiday request.
     * The hours that expire first are used first.
     */
    public async Task<List<HolidayTransaction>> AllocateHours(
        string userId,
        decimal requiredHours,
        DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        if (requiredHours <= 0)
            throw new ValidationException(
                "Required hours must be greater than zero.");

        // Retrieve both holiday accounts belonging to the employee.
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        // This tuple stores the earning being used, the account it belongs to, and the remaining hours in the earning.
        var availableEarnings = new List<(HolidayEarning Earning, Guid AccountId, decimal RemainingHours)>();

        foreach (var account in accounts)
        {
            var earnings = await earningRepo.GetEarningsByUserAndAccount(
                userId, account.Id);

            var transactions = await transactionRepo.GetByAccount(account.Id);

            var accountEarnings = earnings
                .Where(e =>
                    e.EarnedDate <= date &&
                    e.ExpiryDate >= date &&
                    (account.Type != HolidayType.Week6 ||
                     date >= new DateOnly(e.EarnedDate.Year + 1, 5, 1)))
                .Select(e => new
                {
                    Earning = e,
                    RemainingHours = CalculateRemainingHours(
                        e, transactions, date, includeUsedTransactions: true, includeFutureReservations: true)
                })
                .Where(x => x.RemainingHours > 0);

            availableEarnings.AddRange(
                accountEarnings.Select(x =>
                    (x.Earning, account.Id, x.RemainingHours)));
        }

        // FIFO: consume earnings that expire first.
        var orderedEarnings = availableEarnings
            .OrderBy(x => x.Earning.ExpiryDate)
            .ThenBy(x => x.Earning.EarnedDate)
            .ToList();

        var availableBalance = orderedEarnings.Sum(x => x.RemainingHours);

        if (availableBalance < requiredHours)
            throw new ValidationException(
                $"Insufficient holiday hours. Available: {availableBalance:F2}, " +
                $"required: {requiredHours:F2}.");

        var allocations = new List<HolidayTransaction>();
        var hoursToAllocate = requiredHours;

        foreach (var item in orderedEarnings)
        {
            if (hoursToAllocate <= 0)
                break;

            var hoursFromEarning = Math.Min(
                item.RemainingHours,
                hoursToAllocate);

            allocations.Add(new HolidayTransaction
            {
                Id = Guid.NewGuid(),
                HolidayAccountId = item.AccountId,
                HolidayEarningId = item.Earning.Id,
                AmountHours = -hoursFromEarning,
                TransactionDate = date,
                TransactionType = HolidayTransactionType.Used,
                Description = "Holiday request"
            });

            hoursToAllocate -= hoursFromEarning;
        }

        return allocations;
    }

    /*
     * This uses WorkScheduleService to see if a debt is below or equal to one week's worth of work.
     */
    public async Task<bool> IsDebtAllowed(
        string userId,
        decimal debtHours,
        DateOnly date)
    {
        if (debtHours < 0)
            throw new ValidationException(
                "Debt hours cannot be negative.");

        var weeklyHours = await workScheduleService.GetWeeklyHours(
            userId, date);

        return debtHours <= weeklyHours;
    }

    public async Task<decimal> GetProjectedBalance(
        Guid accountId,
        DateOnly checkpoint,
        bool excludeRequestTransactions = false)
    {
        if (accountId == Guid.Empty)
            throw new ValidationException("Account id is required.");

        var account = await accountRepo.GetByIdAsync(accountId)
                      ?? throw new NotFoundException("Holiday account not found.");

        // Calculate actual balance, including future reservations, whose
        // transaction date is on or before the checkpoint.
        var actualBalance = await CalculateBalance(
            account,
            checkpoint,
            includeUsedTransactions: true,
            includeFutureReservations: false,
            excludeRequestTransactions: excludeRequestTransactions
        );

        // Add earnings that have not yet been recorded.
        var projectedEarnings = await earningService.CalculateProjectedEarnings(
            account.UserId,
            accountId,
            checkpoint
        );

        return decimal.Round(actualBalance + projectedEarnings, 2);
    }

    public async Task<decimal> GetUserProjectedBalance(
        string userId,
        DateOnly checkpoint,
        bool excludeRequestTransactions)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        decimal totalBalance = 0;

        foreach (var account in accounts)
        {
            totalBalance += await GetProjectedBalance(
                account.Id,
                checkpoint,
                excludeRequestTransactions
            );
        }

        return decimal.Round(totalBalance, 2);
    }
    
    // Transferred hours have no earned days, so use the employee's own work week
    private async Task<decimal> ConvertToDays(HolidayEarning earning, decimal hours, DateOnly date)
    {
        if (earning.EarnedHours > 0)
            return hours * earning.EarnedDays / earning.EarnedHours;

        var s = await workScheduleService.GetEffective(earning.UserId, date);
        var week = new[] { s.Monday, s.Tuesday, s.Wednesday, s.Thursday, s.Friday };

        return hours / (week.Sum() / week.Count(h => h > 0));
    }
    

    public async Task<List<ExpiringHolidayDto>> GetExpiringHolidays(string userId, DateOnly today)
    {
        var expiryLimit = today.AddMonths(3);

        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var expiringHolidays = new List<ExpiringHolidayDto>();

        foreach (var account in accounts)
        {
            var earnings = await earningRepo.GetEarningsByUserAndAccount(
                userId,
                account.Id
            );

            var transactions = await transactionRepo.GetByAccount(account.Id);

            var expiringEarnings = earnings.Where(e =>
            {
                var selectionDeadline = e.ExpiryDate.AddMonths(-2);

                return e.EarnedDate <= today &&
                       e.ExpiryDate >= today &&
                       e.ExpiryDate <= expiryLimit &&
                       today <= selectionDeadline;
            });

            foreach (var earning in expiringEarnings)
            {
                // Week 6 earnings must be available before they can be used.
                if (account.Type == HolidayType.Week6 &&
                    today < new DateOnly(earning.EarnedDate.Year + 1, 5, 1))
                {
                    continue;
                }

                var remainingHours = CalculateRemainingHours(
                    earning,
                    transactions,
                    today,
                    includeUsedTransactions: true,
                    includeFutureReservations: true
                );

                if (remainingHours <= 0)
                    continue;

                // Convert the remaining hours proportionally into days.
                var remainingDays = await ConvertToDays(earning, remainingHours, today);

                expiringHolidays.Add(new ExpiringHolidayDto(
                    earning.ExpiryDate,
                    earning.ExpiryDate.AddMonths(-2),
                    decimal.Round(remainingDays, 2),
                    decimal.Round(remainingHours, 2)
                ));
            }
        }

        return expiringHolidays
            .GroupBy(e => e.ExpiryDate)
            .Select(group => new ExpiringHolidayDto(
                group.Key,
                group.Key.AddMonths(-2),
                decimal.Round(group.Sum(e => e.RemainingDays), 2),
                decimal.Round(group.Sum(e => e.RemainingHours), 2)
            ))
            .OrderBy(e => e.ExpiryDate)
            .ToList();
    }

    public async Task<List<ExpiringHolidayReminderForAccountantDto>> GetHolidayExpiryRemindersForAccountant(
        DateOnly today)
    {
        // Retrieve all active employees and their holiday accounts.
        var users = await userRepo.GetAll();
        var accounts = await accountRepo.GetAllAsync();

        if (accounts.Count == 0)
            return new List<ExpiringHolidayReminderForAccountantDto>();

        // Create lookups so we can find the account and employee for each earning.
        var usersById = users.ToDictionary(u => u.UserId);
        var accountsById = accounts.ToDictionary(a => a.Id);

        var accountIds = accounts
            .Select(a => a.Id)
            .ToList();

        // Retrieve earnings that could potentially expire within the reminder period.
        // The extra three days allow for differences caused by AddMonths()
        // around the end of February. We apply the exact two-month rule below.
        var latestExpiryDate = today.AddMonths(2).AddDays(3);

        var earnings = await earningRepo.GetExpiringEarnings(
            accountIds,
            today,
            latestExpiryDate
        );

        if (earnings.Count == 0)
            return new List<ExpiringHolidayReminderForAccountantDto>();

        // Retrieve all transactions belonging to the relevant earnings.
        var earningIds = earnings
            .Select(e => e.Id)
            .ToList();

        var transactions = await transactionRepo.GetByEarningIds(
            earningIds,
            today
        );

        // Group transactions once, instead of filtering the full list for every earning.
        var transactionsByEarning = transactions
            .Where(t => t.HolidayEarningId.HasValue)
            .GroupBy(t => t.HolidayEarningId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group.ToList()
            );

        var reminders = new List<ExpiringHolidayReminderForAccountantDto>();

        foreach (var earning in earnings)
        {
            // Find the account belonging to this earning.
            if (!accountsById.TryGetValue(
                    earning.HolidayAccountId,
                    out var account))
            {
                continue;
            }

            // Find the employee belonging to this earning.
            if (!usersById.TryGetValue(
                    earning.UserId,
                    out var user))
            {
                continue;
            }

            // Only show reminders from exactly two months before expiry.
            if (today < earning.ExpiryDate.AddMonths(-2) ||
                today > earning.ExpiryDate)
            {
                continue;
            }

            // Week 6 earnings must be available before they can be used.
            if (account.Type == HolidayType.Week6 &&
                today < new DateOnly(earning.EarnedDate.Year + 1, 5, 1))
            {
                continue;
            }

            // Get the transactions belonging to this specific earning.
            transactionsByEarning.TryGetValue(
                earning.Id,
                out var earningTransactions
            );

            earningTransactions ??= new List<HolidayTransaction>();

            var remainingHours = CalculateRemainingHours(
                earning,
                earningTransactions,
                today,
                includeUsedTransactions: true,
                includeFutureReservations: true
            );

            // Only show earnings that still have hours remaining.
            if (remainingHours <= 0)
                continue;

            // Convert the remaining hours proportionally into days.
            var remainingDays = await ConvertToDays(earning, remainingHours, today);

            reminders.Add(new ExpiringHolidayReminderForAccountantDto(
                user.UserId,
                user.Username,
                earning.ExpiryDate,
                decimal.Round(remainingDays, 2),
                decimal.Round(remainingHours, 2)
            ));
        }

        // Combine earnings belonging to the same employee
        // and having the same expiry date.
        return reminders
            .GroupBy(r => new
            {
                r.UserId,
                r.UserName,
                r.ExpiryDate
            })
            .Select(group => new ExpiringHolidayReminderForAccountantDto(
                group.Key.UserId,
                group.Key.UserName,
                group.Key.ExpiryDate,
                decimal.Round(group.Sum(r => r.RemainingDays), 2),
                decimal.Round(group.Sum(r => r.RemainingHours), 2)
            ))
            .OrderBy(r => r.ExpiryDate)
            .ThenBy(r => r.UserName)
            .ToList();
    }
    
    
    public async Task<List<UpcomingReservationDto>> GetUpcomingReservations(
        string userId,
        DateOnly checkpoint)
    {
        var requests = await requestRepo.GetByUserId(userId);

        var upcomingReservations = new List<UpcomingReservationDto>();

        var approvedRequests = requests.Where(r =>
            r.Status == HolidayRequestStatus.Approved &&
            r.StartDate > checkpoint);

        foreach (var request in approvedRequests)
        {
            var transactions = await transactionRepo.GetByRequestId(request.Id);

            var reservedHours = transactions
                .Where(t =>
                    t.TransactionType == HolidayTransactionType.Reserved &&
                    t.AmountHours < 0)
                .Sum(t => -t.AmountHours);

            if (reservedHours <= 0)
                continue;

            upcomingReservations.Add(new UpcomingReservationDto
            {
                RequestId = request.Id,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                ReservedHours = reservedHours
            });
        }

        return upcomingReservations
            .OrderBy(r => r.StartDate)
            .ToList();
    }
    
    public async Task<ProjectedBalanceDto> GetProjectedBalanceOverview(
        string userId,
        DateOnly checkpoint)
    {
        var balance = await GetUserProjectedBalance(
            userId,
            checkpoint,
            excludeRequestTransactions: false);

        var reservations = await GetUpcomingReservations(userId, checkpoint);

        return new ProjectedBalanceDto
        {
            BalanceHours = balance,
            UpcomingReservations = reservations
        };
    }
}