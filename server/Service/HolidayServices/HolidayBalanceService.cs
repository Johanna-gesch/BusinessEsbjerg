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

/// <summary>
/// Handles the calculation of employee holiday balances,
/// allocation of holiday hours, and holiday expiry information.
/// </summary>
public class HolidayBalanceService(
    IEarningRepo earningRepo,
    ITransactionRepo transactionRepo,
    IAccountRepo accountRepo,
    WorkScheduleService workScheduleService,
    EarningService earningService,
    IUserRepo userRepo,
    IRequestRepo requestRepo)
{
    // ============================================================
    // 1. CURRENT HOLIDAY BALANCE
    // ============================================================

    /// <summary>
    /// Retrieves the available balance for one holiday account.
    /// The balance includes used transactions and all reservations,
    /// including reservations for holidays that start in the future.
    /// This prevents employees from reserving the same hours twice.
    /// </summary>
    public async Task<decimal> GetAvailableBalance(
        Guid accountId,
        DateOnly date)
    {
        if (accountId == Guid.Empty)
            throw new ValidationException("Account id is required.");

        var account = await accountRepo.GetByIdAsync(accountId)
                      ?? throw new NotFoundException("Holiday account not found.");

        return await CalculateBalance(
            account,
            date,
            includeUsedTransactions: true,
            includeFutureReservations: true);
    }

    /// <summary>
    /// Retrieves the available balances for both of an employee's
    /// holiday accounts and returns them separately in a DTO.
    /// </summary>
    public async Task<UserHolidayBalanceDto> GetUserBalance(
        string userId,
        DateOnly date)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var result = new UserHolidayBalanceDto();

        foreach (var account in accounts)
        {
            var balance = await CalculateBalance(
                account,
                date,
                includeUsedTransactions: true,
                includeFutureReservations: true);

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


    // ============================================================
    // 2. PROJECTED HOLIDAY BALANCE
    // ============================================================

    private async Task<decimal> CalculateProjectedBalance(
        HolidayAccount account,
        DateOnly checkpoint,
        bool excludeRequestTransactions = false)
    {
        // Calculate the balance using earnings and transactions
        // that are relevant on the requested checkpoint date.
        var actualBalance = await CalculateBalance(
            account,
            checkpoint,
            includeUsedTransactions: true,
            includeFutureReservations: false,
            excludeRequestTransactions: excludeRequestTransactions);

        // Add earnings that have not yet been recorded in the database
        // but are expected to be earned by the checkpoint date.
        var projectedEarnings = await earningService.CalculateProjectedEarnings(
            account.UserId,
            account.Id,
            checkpoint);

        return decimal.Round(actualBalance + projectedEarnings, 2);
    }

    /// <summary>
    /// Calculates the projected balance of one account on a future date.
    /// It combines the balance from existing earnings and transactions
    /// with earnings that are expected to be recorded by that date.
    ///
    /// Unlike GetAvailableBalance, future reservations are only deducted
    /// when their transaction date is on or before the checkpoint.
    /// </summary>
    public async Task<decimal> GetProjectedBalance(
        Guid accountId,
        DateOnly checkpoint,
        bool excludeRequestTransactions = false)
    {
        if (accountId == Guid.Empty)
            throw new ValidationException("Account id is required.");

        var account = await accountRepo.GetByIdAsync(accountId)
                      ?? throw new NotFoundException("Holiday account not found.");

        return await CalculateProjectedBalance(
            account,
            checkpoint,
            excludeRequestTransactions);
    }

    /// <summary>
    /// Calculates the combined projected balance of both holiday accounts
    /// belonging to an employee.
    /// </summary>
    public async Task<decimal> GetUserProjectedBalance(
        string userId,
        DateOnly checkpoint,
        bool excludeRequestTransactions)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        decimal totalBalance = 0;

        foreach (var account in accounts)
        {
            totalBalance += await CalculateProjectedBalance(
                account,
                checkpoint,
                excludeRequestTransactions
            );
        }

        return decimal.Round(totalBalance, 2);
    }

    /// <summary>
    /// Retrieves the projected balance together with the employee's
    /// upcoming approved holiday reservations.
    /// The reservations are displayed separately from the projected balance.
    /// </summary>
    public async Task<ProjectedBalanceDto> GetProjectedBalanceOverview(
        string userId,
        DateOnly checkpoint)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var week1_5Account = accounts.SingleOrDefault(a => a.Type == HolidayType.Week1_5);

        var week6Account = accounts.SingleOrDefault(a => a.Type == HolidayType.Week6);

        decimal week1_5Balance = 0;
        decimal week6Balance = 0;

        if (week1_5Account != null)
        {
            week1_5Balance = await CalculateProjectedBalance(
                week1_5Account,
                checkpoint);
        }

        if (week6Account != null)
        {
            week6Balance = await CalculateProjectedBalance(
                week6Account,
                checkpoint);
        }

        var reservations = await GetUpcomingReservations(userId, checkpoint);

        week1_5Balance = decimal.Round(week1_5Balance, 2);
        week6Balance = decimal.Round(week6Balance, 2);
        
        var averageDailyHours = await workScheduleService.GetAverageDailyHours(
            userId,
            checkpoint);

        return new ProjectedBalanceDto
        {
            BalanceHours = decimal.Round(week1_5Balance + week6Balance, 2),
            Week1_5BalanceHours = week1_5Balance,
            Week6BalanceHours = week6Balance,
            UpcomingReservations = reservations,
            AverageDailyHours = averageDailyHours
        };
    }

    /// <summary>
    /// Retrieves approved holiday requests that start after the checkpoint.
    /// Their reserved hours are returned separately so the employee
    /// can see which future holidays have already been approved.
    /// </summary>
    public async Task<List<UpcomingReservationDto>> GetUpcomingReservations(
        string userId,
        DateOnly checkpoint)
    {
        var requests = await requestRepo.GetByUserId(userId);

        var approvedRequests = requests
            .Where(r =>
                r.Status == HolidayRequestStatus.Approved &&
                r.StartDate > checkpoint)
            .ToList();

        if (approvedRequests.Count == 0)
            return new List<UpcomingReservationDto>();

        // Retrieve transactions for all upcoming approved requests at once.
        var requestIds = approvedRequests
            .Select(r => r.Id)
            .ToList();

        var transactions = await transactionRepo.GetByRequestIds(requestIds);

        // Group transactions by request so they can be matched efficiently.
        var transactionsByRequest = transactions
            .Where(t => t.HolidayRequestId.HasValue)
            .GroupBy(t => t.HolidayRequestId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group.ToList());

        var upcomingReservations = new List<UpcomingReservationDto>();

        foreach (var request in approvedRequests)
        {
            if (!transactionsByRequest.TryGetValue(
                    request.Id,
                    out var requestTransactions))
            {
                continue;
            }

            // Only consider negative Reserved transactions.
            var reservedTransactions = requestTransactions
                .Where(t =>
                    t.TransactionType == HolidayTransactionType.Reserved &&
                    t.AmountHours < 0)
                .ToList();

            var reservedHours = reservedTransactions
                .Sum(t => -t.AmountHours);

            if (reservedHours <= 0)
                continue;

            // Show the account type only if all reserved transactions
            // belong to exactly one distinct account.
            HolidayType? accountType = null;

            var accountIds = reservedTransactions
                .Select(t => t.HolidayAccountId)
                .Distinct()
                .ToList();

            if (accountIds.Count == 1)
            {
                var account = await accountRepo.GetByIdAsync(accountIds[0]);

                accountType = account?.Type;
            }

            upcomingReservations.Add(new UpcomingReservationDto
            {
                RequestId = request.Id,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                ReservedHours = reservedHours,
                AccountType = accountType
            });
        }

        return upcomingReservations
            .OrderBy(r => r.StartDate)
            .ToList();
    }


    // ============================================================
    // 3. HOLIDAY HOUR ALLOCATION AND DEBT
    // ============================================================

    /// <summary>
    /// Determines which individual earnings should cover a holiday request.
    /// Earnings with the earliest expiry date are used first (FIFO).
    ///
    /// The method returns the transactions that represent the allocation.
    /// It does not save them to the database itself.
    /// </summary>
    public async Task<List<HolidayTransaction>> AllocateHours(
        string userId,
        Guid accountId,
        decimal requiredHours,
        DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        if (accountId == Guid.Empty)
            throw new ValidationException("Account id is required.");

        if (requiredHours <= 0)
            throw new ValidationException(
                "Required hours must be greater than zero.");

        var account = await accountRepo.GetByIdAsync(accountId);

        if (account is null || account.UserId != userId)
            throw new ValidationException("The selected account doesn't belong to this user");

        var earnings = await earningRepo.GetEarningsByUserAndAccount(
            userId,
            account.Id);

        var transactions = await transactionRepo.GetByAccount(account.Id);

        // Only include earnings that have been earned, have not expired,
        // and are available for use on the requested date.
        var availableEarnings = earnings
            .Where(e =>
                e.EarnedDate <= date &&
                e.ExpiryDate >= date &&
                (account.Type != HolidayType.Week6 ||
                 date >= new DateOnly(e.EarnedDate.Year + 1, 5, 1)))
            .Select(e => new
            {
                Earning = e,
                RemainingHours = CalculateRemainingHours(
                    e,
                    transactions,
                    date,
                    includeUsedTransactions: true,
                    includeFutureReservations: true)
            })
            .Where(x => x.RemainingHours > 0)
            // FIFO: use the earnings that expire first.
            .OrderBy(x => x.Earning.ExpiryDate)
            .ThenBy(x => x.Earning.EarnedDate)
            .ToList();
        ;

        var availableBalance = availableEarnings.Sum(x => x.RemainingHours);

        if (availableBalance < requiredHours)
            throw new ValidationException(
                $"Insufficient holiday hours. Available: {availableBalance:F2}, " +
                $"required: {requiredHours:F2}.");

        var allocations = new List<HolidayTransaction>();
        var hoursToAllocate = requiredHours;

        foreach (var item in availableEarnings)
        {
            if (hoursToAllocate <= 0)
                break;

            // Take either all remaining hours from this earning
            // or only the hours still needed for the request.
            var hoursFromEarning = Math.Min(
                item.RemainingHours,
                hoursToAllocate);

            allocations.Add(new HolidayTransaction
            {
                Id = Guid.NewGuid(),
                HolidayAccountId = accountId,
                HolidayEarningId = item.Earning.Id,
                AmountHours = -hoursFromEarning,
                TransactionDate = date,
                CreatedAt = DateOnly.FromDateTime(DateTime.Today),
                TransactionType = HolidayTransactionType.Reserved,
                Description = "Holiday request"
            });

            hoursToAllocate -= hoursFromEarning;
        }

        return allocations;
    }

    /// <summary>
    /// Checks whether an employee's debt is within the allowed limit.
    /// The maximum allowed debt is one scheduled working week.
    /// </summary>
    public async Task<bool> IsDebtAllowed(
        string userId,
        decimal debtHours,
        DateOnly date)
    {
        if (debtHours < 0)
            throw new ValidationException(
                "Debt hours cannot be negative.");

        var weeklyHours = await workScheduleService.GetWeeklyHours(
            userId,
            date);

        return debtHours <= weeklyHours;
    }


    // ============================================================
    // 4. EXPIRING HOLIDAYS
    // ============================================================

    /// <summary>
    /// Retrieves an employee's remaining holiday hours that are
    /// approaching their expiry date.
    ///
    /// Only earnings within the next three months are considered.
    /// The employee must also still be within the two-month
    /// selection period before expiry.
    /// </summary>
    public async Task<List<ExpiringHolidayDto>> GetExpiringHolidays(
        string userId,
        DateOnly today)
    {
        var expiryLimit = today.AddMonths(3);

        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        var expiringHolidays = new List<ExpiringHolidayDto>();

        foreach (var account in accounts)
        {
            var earnings = await earningRepo.GetEarningsByUserAndAccount(
                userId,
                account.Id);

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
                // Week 6 earnings must have reached their availability date.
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

                // There is nothing to remind the employee about
                // if all hours have already been used or reserved.
                if (remainingHours <= 0)
                    continue;

                // Convert the remaining hours proportionally into days.
                var remainingDays = earning.EarnedHours > 0
                    ? remainingHours * earning.EarnedDays / earning.EarnedHours
                    : 0;

                expiringHolidays.Add(new ExpiringHolidayDto(
                    earning.ExpiryDate,
                    earning.ExpiryDate.AddMonths(-2),
                    decimal.Round(remainingDays, 2),
                    decimal.Round(remainingHours, 2),
                    account.Type
                ));
            }
        }

        // Combine earnings that share the same expiry date.
        return expiringHolidays
            .GroupBy(e => new { e.ExpiryDate, e.AccountType })            .Select(group => new ExpiringHolidayDto(
                group.Key.ExpiryDate,
                group.Key.ExpiryDate.AddMonths(-2),
                decimal.Round(group.Sum(e => e.RemainingDays), 2),
                decimal.Round(group.Sum(e => e.RemainingHours), 2),
                group.Key.AccountType
            ))
            .OrderBy(e => e.ExpiryDate)
            .ToList();
    }

    /// <summary>
    /// Retrieves upcoming holiday expiry reminders for the accountant.
    /// Reminders are grouped by employee and expiry date.
    /// </summary>
    public async Task<List<ExpiringHolidayReminderForAccountantDto>>
        GetHolidayExpiryRemindersForAccountant(DateOnly today)
    {
        // Retrieve all employees and their holiday accounts.
        var users = await userRepo.GetAll();
        var accounts = await accountRepo.GetAllAsync();

        if (accounts.Count == 0)
            return new List<ExpiringHolidayReminderForAccountantDto>();

        // Create lookups so we can find the account and employee
        // belonging to each earning.
        var usersById = users.ToDictionary(u => u.UserId);
        var accountsById = accounts.ToDictionary(a => a.Id);

        var accountIds = accounts
            .Select(a => a.Id)
            .ToList();

        // Retrieve earnings that could potentially expire within
        // the reminder period.
        //
        // The extra three days allow for differences caused by
        // AddMonths() around the end of February. The exact two-month
        // rule is checked later.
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

        // Group transactions by earning so we do not need to
        // search through the entire transaction list for every earning.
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

            // Week 6 earnings must have reached their availability date.
            if (account.Type == HolidayType.Week6 &&
                today < new DateOnly(earning.EarnedDate.Year + 1, 5, 1))
            {
                continue;
            }

            // Retrieve the transactions belonging to this earning.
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

            if (remainingHours <= 0)
                continue;

            // Convert the remaining hours proportionally into days.
            var remainingDays = earning.EarnedHours > 0
                ? remainingHours * earning.EarnedDays / earning.EarnedHours
                : 0;

            reminders.Add(new ExpiringHolidayReminderForAccountantDto(
                user.UserId,
                user.Username,
                earning.ExpiryDate,
                decimal.Round(remainingDays, 2),
                decimal.Round(remainingHours, 2),
                account.Type
            ));
        }

        // Combine earnings belonging to the same employee
        // and having the same expiry date.
        return reminders
            .GroupBy(r => new
            {
                r.UserId,
                r.UserName,
                r.ExpiryDate,
                r.AccountType
            })
            .Select(group => new ExpiringHolidayReminderForAccountantDto(
                group.Key.UserId,
                group.Key.UserName,
                group.Key.ExpiryDate,
                decimal.Round(group.Sum(r => r.RemainingDays), 2),
                decimal.Round(group.Sum(r => r.RemainingHours), 2),
                group.Key.AccountType
            ))
            .OrderBy(r => r.ExpiryDate)
            .ThenBy(r => r.UserName)
            .ToList();
    }


    // ============================================================
    // 5. PRIVATE BALANCE CALCULATIONS
    // ============================================================

    /// <summary>
    /// Calculates the balance of one account by going through
    /// its earnings and adding the remaining hours from each eligible earning.
    ///
    /// An earning is eligible when:
    /// - It has been earned by the requested date.
    /// - It has not expired.
    /// - If it belongs to Week 6, it has reached its availability date.
    /// </summary>
    private async Task<decimal> CalculateBalance(
        HolidayAccount account,
        DateOnly date,
        bool includeUsedTransactions,
        bool includeFutureReservations,
        bool excludeRequestTransactions = false)
    {
        var earnings = await earningRepo.GetEarningsByUserAndAccount(
            account.UserId,
            account.Id);

        var transactions = await transactionRepo.GetByAccount(account.Id);

        decimal balance = 0;

        foreach (var earning in earnings)
        {
            // The earning must have been earned by the requested date
            // and must not have expired.
            if (earning.EarnedDate > date || earning.ExpiryDate < date)
                continue;

            // Week 6 earnings become available on May 1
            // in the year after they were earned.
            if (account.Type == HolidayType.Week6 &&
                date < new DateOnly(earning.EarnedDate.Year + 1, 5, 1))
            {
                continue;
            }

            balance += CalculateRemainingHours(
                earning,
                transactions,
                date,
                includeUsedTransactions,
                includeFutureReservations,
                excludeRequestTransactions);
        }

        return decimal.Round(balance, 2);
    }

    /// <summary>
    /// Calculates the remaining hours in one earning.
    ///
    /// The earning's original hours are combined with its transactions.
    /// Negative transactions deduct hours, while positive transactions
    /// add hours back.
    ///
    /// The parameters determine which transaction types and dates
    /// should be included in the calculation.
    /// </summary>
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
}