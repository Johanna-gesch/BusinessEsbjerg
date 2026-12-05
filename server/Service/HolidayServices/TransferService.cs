using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;
using Service.DTOs.TransferDTOs;

namespace Service.HolidayServices;

/**
 * Transfers up to one week of Week1_5 holiday to the next period.
 */
public class TransferService(
    ITransferRequestRepo transferRepo,
    IAccountRepo accountRepo,
    IEarningRepo earningRepo,
    ITransactionRepo transactionRepo,
    IUserRepo userRepo,
    WorkScheduleService workScheduleService,
    IUnitOfWork unitOfWork)
{
    private const int MaxTransferDays = 5;
    private const int MaxRejectionReasonLength = 255;

    // The hours left on one earning
    private record Remaining(HolidayEarning Earning, decimal Hours);

    private async Task<HolidayAccount> GetWeek1_5Account(string userId)
    {
        var accounts = await accountRepo.GetUserAccountsAsync(userId);

        return accounts.FirstOrDefault(a => a.Type == HolidayType.Week1_5)
               ?? throw new NotFoundException("Holiday account not found.");
    }

    // Earned hours plus all plus and minus transactions
    private async Task<List<Remaining>> GetRemaining(
        HolidayAccount account,
        DateOnly today)
    {
        var earnings = (await earningRepo.GetEarningsByUserAndAccount(
                account.UserId, account.Id))
            .Where(e => e.EarnedDate <= today && e.ExpiryDate >= today)
            .ToList();
    
        var earningIds = earnings.Select(e => e.Id).ToList();
    
        var transactions = await transactionRepo.GetByEarningIds(
            earningIds, today);
    
        var transactionTotals = transactions
            .Where(t => t.HolidayEarningId.HasValue &&
                        t.TransactionType != HolidayTransactionType.Earned)
            .GroupBy(t => t.HolidayEarningId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(t => t.AmountHours));
    
        return earnings
            .Select(e => new Remaining(
                e,
                e.EarnedHours + transactionTotals.GetValueOrDefault(e.Id, 0)))
            .Where(r => r.Hours > 0)
            .ToList();
    }

    // A day is the average work day, so 5 days is one full work week.
    private async Task<(decimal HoursPerDay, int WorkDays)> GetWorkWeek(
        string userId,
        DateOnly date)
    {
        var schedule = await workScheduleService.GetEffective(userId, date);

        var hours = new[]
        {
            schedule.Monday,
            schedule.Tuesday,
            schedule.Wednesday,
            schedule.Thursday,
            schedule.Friday
        };

        var workDays = hours.Count(h => h > 0);

        if (workDays == 0)
            throw new ValidationException("At least one workday is required.");

        return (hours.Sum() / workDays, workDays);
    }


    // Returns the maximum number of whole days the employee can transfer.
    public async Task<TransferOptionDto> GetOption(string userId, DateOnly today)
    {
        var (_, option) = await GetOptionDetails(userId, today);
        return option;
    }


    // Saves the employee's request. The balance is not changed yet.
    public async Task Create(string userId, int days, DateOnly today)
    {
        if (days < 1 || days > MaxTransferDays)
            throw new ValidationException(
                $"You can transfer between 1 and {MaxTransferDays} whole days.");

        var (account, option) = await GetOptionDetails(userId, today);

        if (days > option.MaxDays)
            throw new ValidationException(
                $"You can transfer at most {option.MaxDays} days right now.");

        await transferRepo.Insert(new HolidayTransferRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = account.Id,
            Days = days,
            Hours = decimal.Round(days * option.HoursPerDay, 2),
            FromExpiryDate = option.ExpiryDate
                             ?? throw new ValidationException("There is no holiday available to transfer."),
            Status = HolidayRequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        });
    }

    // Returns the current employee's transfer requests.
    public async Task<List<TransferRequestDto>> GetForUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        var user = await userRepo.GetById(userId);
        var requests = await transferRepo.GetByUserId(userId);

        return requests
            .Select(r => ToDto(r, user?.Username ?? "Unknown"))
            .ToList();
    }

    // Returns all transfer requests, with pending requests first.
    public async Task<List<TransferRequestDto>> GetAll()
    {
        var usernames = (await userRepo.GetAll())
            .ToDictionary(user => user.UserId, user => user.Username);

        var requests = await transferRepo.GetAll();

        return requests
            .OrderBy(r => r.Status == HolidayRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => ToDto(r, usernames.GetValueOrDefault(r.UserId, "Unknown")))
            .ToList();
    }

    // Allows an accountant to approve or reject a pending request.
    public async Task UpdateStatus(
        Guid requestId,
        HolidayRequestStatus status,
        DateOnly today,
        string? rejectionReason = null)
    {
        if (status != HolidayRequestStatus.Approved &&
            status != HolidayRequestStatus.Rejected)
            throw new ValidationException("A transfer request can only be approved or rejected.");

        var request = await transferRepo.GetById(requestId)
                      ?? throw new NotFoundException("Transfer request not found.");

        if (request.Status != HolidayRequestStatus.Pending)
            throw new ValidationException("Only pending requests can be updated.");

        if (status == HolidayRequestStatus.Approved)
        {
            await Approve(request, today);
            return;
        }

        var reason = rejectionReason?.Trim();

        if (string.IsNullOrWhiteSpace(reason))
            throw new ValidationException("A rejection reason is required.");

        if (reason.Length > MaxRejectionReasonLength)
            throw new ValidationException(
                $"The rejection reason can be at most {MaxRejectionReasonLength} characters.");

        request.Status = HolidayRequestStatus.Rejected;
        request.RejectionReason = reason;
        request.DecidedAt = DateTime.UtcNow;

        await transferRepo.Update(request);
    }

    // Moves the requested hours from the expiring earning to a new earning.
    private async Task Approve(HolidayTransferRequest request, DateOnly today)
    {
        if (today > request.FromExpiryDate)
            throw new ValidationException("The deadline for this transfer has passed.");

        if (request.Days < 1 || request.Days > MaxTransferDays || request.Hours <= 0)
            throw new ValidationException("The transfer request contains an invalid amount.");

        var account = await GetWeek1_5Account(request.UserId);

        if (account.Id != request.HolidayAccountId)
            throw new ValidationException("The holiday account for this request is invalid.");

        // Recheck the balance because it may have changed since the request was submitted.
        var sources = (await GetRemaining(account, today))
            .Where(r => r.Earning.ExpiryDate == request.FromExpiryDate)
            .OrderBy(r => r.Earning.EarnedDate)
            .ToList();

        if (decimal.Round(sources.Sum(r => r.Hours), 2) < request.Hours)
            throw new ValidationException(
                "The employee no longer has enough holiday to transfer.");
        
        var carriedEarning = new HolidayEarning
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            HolidayAccountId = account.Id,
            EarnedDate = sources.Max(r => r.Earning.EarnedDate).AddDays(1),
            EarnedHours = 0,
            EarnedDays = 0,
            ExpiryDate = request.FromExpiryDate.AddYears(1)
        };

        await unitOfWork.BeginTransactionAsync();

        try
        {
            await earningRepo.Insert(carriedEarning);

            var hoursLeftToTransfer = request.Hours;

            foreach (var source in sources)
            {
                if (hoursLeftToTransfer <= 0)
                    break;

                var hoursFromSource = Math.Min(source.Hours, hoursLeftToTransfer);

                await transactionRepo.Insert(CreateTransaction(
                    account.Id,
                    source.Earning.Id,
                    -hoursFromSource,
                    today,
                    HolidayTransactionType.TransferredOut,
                    "Transferred to the next holiday year"));

                hoursLeftToTransfer -= hoursFromSource;
            }

            await transactionRepo.Insert(CreateTransaction(
                account.Id,
                carriedEarning.Id,
                request.Hours,
                today,
                HolidayTransactionType.TransferredIn,
                "Transferred from the previous holiday year"));

            request.Status = HolidayRequestStatus.Approved;
            request.DecidedAt = DateTime.UtcNow;

            await transferRepo.Update(request);
            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }
    
    private static HolidayTransaction CreateTransaction(
        Guid accountId,
        Guid earningId,
        decimal hours,
        DateOnly date,
        HolidayTransactionType type,
        string description) => new()
    {
        Id = Guid.NewGuid(),
        HolidayAccountId = accountId,
        HolidayEarningId = earningId,
        AmountHours = hours,
        TransactionDate = date,
        TransactionType = type,
        Description = description
    };

    private static TransferRequestDto ToDto(
        HolidayTransferRequest request,
        string username) => new()
    {
        Id = request.Id,
        UserName = username,
        Days = request.Days,
        Hours = request.Hours,
        FromExpiryDate = request.FromExpiryDate,
        Status = request.Status,
        CreatedAt = request.CreatedAt,
        RejectionReason = request.RejectionReason
    };
    
    private async Task<(HolidayAccount Account, TransferOptionDto Option)>
        GetOptionDetails(string userId, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        var account = await GetWeek1_5Account(userId);
        var remaining = await GetRemaining(account, today);

        if (remaining.Count == 0)
            return (account, new TransferOptionDto());

        // Only the holiday that expires first can be transferred.
        var expiryDate = remaining.Min(r => r.Earning.ExpiryDate);

        var requests = await transferRepo.GetByUserId(userId);
        var alreadyRequested = requests.Any(r =>
            r.FromExpiryDate == expiryDate &&
            (r.Status == HolidayRequestStatus.Pending ||
             r.Status == HolidayRequestStatus.Approved));

        if (alreadyRequested)
            return (account, new TransferOptionDto { ExpiryDate = expiryDate });

        var (hoursPerDay, workDays) = await GetWorkWeek(userId, today);

        var availableHours = remaining
            .Where(r => r.Earning.ExpiryDate == expiryDate)
            .Sum(r => r.Hours);

        var wholeDaysAvailable = (int)Math.Floor(
            decimal.Round(availableHours, 2) / hoursPerDay);

        var option = new TransferOptionDto
        {
            ExpiryDate = expiryDate,
            MaxDays = Math.Min(wholeDaysAvailable, Math.Min(workDays, MaxTransferDays)),
            HoursPerDay = hoursPerDay
        };

        return (account, option);
    }
}