using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;
using Service.DTOs.RequestDTOs;

namespace Service.HolidayServices;

public class RequestService(
    IRequestRepo repo,
    WorkScheduleService workScheduleService,
    HolidayBalanceService holidayBalanceService,
    CalendarDayService calendarDayService,
    ITransactionRepo transactionRepo,
    IUserRepo userRepo,
    IAccountRepo accountRepo,
    IUnitOfWork unitOfWork)
{
    private const int MaxRejectionReasonLength = 255;

    public async Task<List<HolidayRequestDto>> GetAllRequests()
    {
        var requests = await repo.GetAll();

        // One query for all users, then look the name up in memory
        var usernames = (await userRepo.GetAll())
            .ToDictionary(u => u.UserId, u => u.Username);

        return requests
            .OrderBy(r => r.Status == HolidayRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAt)
            .Select(r => ToDto(r, usernames.GetValueOrDefault(r.UserId, "Unknown")))
            .ToList();
    }

    public async Task<List<HolidayRequestDto>> GetRequestsForUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        var user = await userRepo.GetById(userId);
        var requests = await repo.GetByUserId(userId);

        if (requests.Count == 0)
            return new List<HolidayRequestDto>();

        var requestIds = requests.Select(r => r.Id).ToList();

        var transactions = await transactionRepo.GetByRequestIds(requestIds);

        var transactionsByRequest = transactions
            .Where(t => t.HolidayRequestId.HasValue)
            .GroupBy(t => t.HolidayRequestId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        var result = new List<HolidayRequestDto>();

        foreach (var request in requests)
        {
            HolidayType? accountType = null;

            if (transactionsByRequest.TryGetValue(request.Id, out var requestTransactions))
            {
                var accountIds = requestTransactions
                    .Select(t => t.HolidayAccountId)
                    .Distinct()
                    .ToList();

                if (accountIds.Count == 1)
                {
                    var account = await accountRepo.GetByIdAsync(accountIds[0]);
                    accountType = account?.Type;
                }
            }

            result.Add(new HolidayRequestDto
            {
                Id = request.Id,
                UserName = user?.Username ?? "Unknown",
                CreatedAt = request.CreatedAt,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                Status = request.Status,
                RejectionReason = request.RejectionReason,
                CancellationReason = request.CancellationReason,
                AccountType = accountType
            });
        }

        return result;
    }

    public async Task<HolidayRequest> GetById(Guid id)
    {
        if (id == Guid.Empty)
            throw new ValidationException("Request Id can't be empty.");

        return await repo.GetById(id) ??
               throw new NotFoundException($"Request with this Id {id} is not found.");
    }

    public async Task CreateRequestAsync(CreateRequestDto dto, string userId)
    {
        if (dto.StartDate > dto.EndDate)
            throw new ValidationException(
                "The holiday must start before or on the end date.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        if (dto.HolidayAccountId == Guid.Empty)
            throw new ValidationException("Holiday account is required.");

        var account = await accountRepo.GetByIdAsync(dto.HolidayAccountId);

        if (account is null || account.UserId != userId)
            throw new ValidationException(
                "The selected holiday account does not belong to this user.");

        if (await IsOverlapAsync(userId, dto.StartDate, dto.EndDate))
            throw new ValidationException(
                "There is overlap with another one of your requests.");


        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = dto.HolidayAccountId,
            CreatedAt = DateTime.UtcNow,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = HolidayRequestStatus.Pending
        };

        await repo.Insert(request);
    }

    private static HolidayRequestDto ToDto(HolidayRequest request, string username) => new()
    {
        Id = request.Id,
        UserName = username,
        CreatedAt = request.CreatedAt,
        StartDate = request.StartDate,
        EndDate = request.EndDate,
        Status = request.Status,
        RejectionReason = request.RejectionReason,
        CancellationReason = request.CancellationReason
    };

    private Task<bool> IsOverlapAsync(
        string userId,
        DateOnly startDate,
        DateOnly endDate)
    {
        return repo.HasOverlappingRequest(userId, startDate, endDate);
    }

    public async Task UpdateRequestStatusAsync(
        Guid requestId,
        HolidayRequestStatus status,
        string? rejectionReason = null)
    {
        if (status != HolidayRequestStatus.Approved &&
            status != HolidayRequestStatus.Rejected)
            throw new ValidationException("Admins can only approve or reject requests.");

        var request = await GetById(requestId);

        if (request.Status != HolidayRequestStatus.Pending)
            throw new ValidationException("Only pending requests can be updated.");

        if (status == HolidayRequestStatus.Rejected)
        {
            // The employee must be told why, so a reason is required
            var reason = rejectionReason?.Trim();

            if (string.IsNullOrEmpty(reason))
                throw new ValidationException("A rejection reason is required.");

            if (reason.Length > MaxRejectionReasonLength)
                throw new ValidationException(
                    $"The rejection reason can be at most {MaxRejectionReasonLength} characters.");

            request.Status = HolidayRequestStatus.Rejected;
            request.RejectionReason = reason; // saved in the database
            await repo.Update(request);
            return;
        }

        await ApproveRequestAsync(request);
    }

    private async Task ApproveRequestAsync(
        HolidayRequest request,
        string? accountantId = null,
        bool insertRequest = false,
        List<HolidayRequest>? existingRequests = null)
    {
        var calculationDate = DateOnly.FromDateTime(DateTime.UtcNow);

        var publicHolidays = await calendarDayService.GetHolidayDates(
            request.StartDate,
            request.EndDate);

        var requiredHours = await workScheduleService.CalculateRequiredHoursAsync(
            request.UserId,
            request.StartDate,
            request.EndDate,
            publicHolidays);

        if (request.HolidayAccountId is null ||
            request.HolidayAccountId == Guid.Empty)
        {
            throw new ValidationException(
                "This request does not have a selected holiday account.");
        }

        var accountBalance = await holidayBalanceService.GetAvailableBalance(
            request.HolidayAccountId.Value,
            calculationDate);

        var debtHours = Math.Max(
            0,
            requiredHours - accountBalance);

        if (!await holidayBalanceService.IsDebtAllowed(
                request.UserId,
                debtHours,
                request.StartDate))
        {
            throw new ValidationException(
                "The request exceeds the permitted holiday debt.");
        }

        await ValidateAugust31Balances(request, existingRequests);

        //Math.Max ensures that a negative account balance doesn't result in a negative allocation.
        var hoursToAllocate = Math.Min(requiredHours, Math.Max(0, accountBalance));

        var transactions = hoursToAllocate > 0
            ? await holidayBalanceService.AllocateHours(
                request.UserId,
                request.HolidayAccountId.Value,
                hoursToAllocate,
                calculationDate)
            : new List<HolidayTransaction>();

        await unitOfWork.BeginTransactionAsync();

        try
        {
            request.Status = HolidayRequestStatus.Approved;

            if (accountantId != null)
            {
                request.ApprovedByUserId = accountantId;
                request.ApprovedAt = DateTime.UtcNow;
            }

            // A new request must be inserted before its transactions,
            // so the transactions can reference its ID.
            if (insertRequest)
            {
                await repo.Insert(request);
            }

            foreach (var transaction in transactions)
            {
                transaction.HolidayRequestId = request.Id;
                transaction.TransactionType = HolidayTransactionType.Reserved;
                transaction.TransactionDate = request.StartDate;
                transaction.Description =
                    $"Holiday request ({request.StartDate:dd-MM-yyyy} to {request.EndDate:dd-MM-yyyy})";
            }

            if (transactions.Count > 0)
            {
                await transactionRepo.InsertMany(transactions);
            }

            if (!insertRequest)
            {
                await repo.Update(request);
            }

            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task CancelRequestAsync(Guid requestId, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        var request = await GetById(requestId);

        if (request.UserId != userId)
            throw new ValidationException("You can only cancel your own requests.");

        if (request.Status != HolidayRequestStatus.Pending && request.Status != HolidayRequestStatus.Approved)
            throw new ValidationException("Only pending or approved requests can be cancelled.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (request.Status == HolidayRequestStatus.Approved &&
            request.StartDate <= today)
            throw new ValidationException("An approved request can only be cancelled before the holiday starts.");

        await unitOfWork.BeginTransactionAsync();
        //This reverses all reserved earnings in the transaction history.
        try
        {
            //Only approved requests have reserved holiday transactions.
            if (request.Status == HolidayRequestStatus.Approved)
            {
                var reservedTransactions =
                    await transactionRepo.GetReservedByRequestId(request.Id);

                var reversals = reservedTransactions.Select(transaction =>
                    new HolidayTransaction
                    {
                        Id = Guid.NewGuid(),
                        HolidayAccountId = transaction.HolidayAccountId,
                        HolidayEarningId = transaction.HolidayEarningId,
                        HolidayRequestId = request.Id,
                        AmountHours = -transaction.AmountHours,
                        TransactionDate = today,
                        CreatedAt = DateOnly.FromDateTime(DateTime.Today),
                        TransactionType = HolidayTransactionType.Adjustment,
                        Description =
                            $"Cancellation of holiday request ({request.StartDate:dd-MM-yyyy} to {request.EndDate:dd-MM-yyyy})"
                    }).ToList();

                if (reversals.Count > 0)
                {
                    await transactionRepo.InsertMany(reversals);
                }
            }

            request.Status = HolidayRequestStatus.Cancelled;

            await repo.Update(request);

            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    private async Task ValidateAugust31Balances(
        HolidayRequest currentRequest,
        List<HolidayRequest>? existingRequests = null)
    {
        var requests = existingRequests ?? await repo.GetByUserId(currentRequest.UserId);

        // Include approved requests, but exclude the current request
        // so that we can add it exactly once below.
        var qualifyingRequests = requests
            .Where(r =>
                r.Id != currentRequest.Id &&
                r.Status == HolidayRequestStatus.Approved)
            .ToList();

        // The request currently being reviewed must also count.
        qualifyingRequests.Add(currentRequest);

        // Determine the first and last holiday years affected.
        // A holiday year runs from September 1 to August 31.
        int firstCheckpointYear =
            currentRequest.StartDate.Month >= 9
                ? currentRequest.StartDate.Year + 1
                : currentRequest.StartDate.Year;

        int lastCheckpointYear =
            currentRequest.EndDate.Month >= 9
                ? currentRequest.EndDate.Year + 1
                : currentRequest.EndDate.Year;

        for (int year = firstCheckpointYear;
             year <= lastCheckpointYear;
             year++)
        {
            var checkpoint = new DateOnly(year, 8, 31);

            var holidayYearStart = new DateOnly(year - 1, 9, 1);

            var publicHolidays = await calendarDayService.GetHolidayDates(
                holidayYearStart,
                checkpoint);

            var schedules = await workScheduleService.GetSchedulesForPeriod(
                currentRequest.UserId,
                holidayYearStart,
                checkpoint);

            // Calculate the projected balance before holiday usage.
            var projectedBalance =
                await holidayBalanceService.GetUserProjectedBalance(
                    currentRequest.UserId,
                    checkpoint,
                    excludeRequestTransactions: true
                );

            decimal approvedHolidayHours = 0;

            foreach (var request in qualifyingRequests)
            {
                // Find the part of this request that belongs to
                // the holiday year being checked.
                var periodStart = request.StartDate < holidayYearStart
                    ? holidayYearStart
                    : request.StartDate;

                var periodEnd = request.EndDate > checkpoint
                    ? checkpoint
                    : request.EndDate;

                // This request does not overlap the holiday year.
                if (periodStart > periodEnd)
                    continue;

                var requestHolidays = publicHolidays
                    .Where(d => d >= periodStart && d <= periodEnd)
                    .ToHashSet();

                var requiredHours = workScheduleService.CalculateRequiredHours(
                    periodStart,
                    periodEnd,
                    requestHolidays,
                    schedules);

                approvedHolidayHours += requiredHours;
            }

            var remainingBalance =
                projectedBalance - approvedHolidayHours;

            if (remainingBalance < 0)
            {
                throw new ValidationException(
                    $"Approving this request would result in a negative " +
                    $"holiday balance on August 31, {year}. " +
                    $"Projected balance: {remainingBalance:F2} hours."
                );
            }
        }
    }

    public async Task CreateHolidayForUserAsync(
        CreateRequestDto dto,
        string userId,
        string accountantId)
    {
        if (dto.StartDate > dto.EndDate)
            throw new ValidationException(
                "The holiday must start before or on the end date.");

        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id is required.");

        if (string.IsNullOrWhiteSpace(accountantId))
            throw new ValidationException("Accountant id is required.");

        var user = await userRepo.GetById(userId);

        if (user == null)
            throw new NotFoundException("The employee was not found.");

        if (dto.HolidayAccountId == Guid.Empty)
            throw new ValidationException("Holiday account is required.");

        var account = await accountRepo.GetByIdAsync(dto.HolidayAccountId);

        if (account == null || account.UserId != userId)
            throw new ValidationException(
                "The selected holiday account does not belong to this employee.");

        var existingRequests = await repo.GetByUserId(userId);

        if (existingRequests.Any(r =>
                r.Status != HolidayRequestStatus.Rejected &&
                r.Status != HolidayRequestStatus.Cancelled &&
                dto.StartDate <= r.EndDate &&
                dto.EndDate >= r.StartDate))
        {
            throw new ValidationException(
                "There is overlap with another one of the employee's requests.");
        }

        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = dto.HolidayAccountId,
            CreatedAt = DateTime.UtcNow,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = HolidayRequestStatus.Pending
        };

        await ApproveRequestAsync(
            request,
            accountantId,
            insertRequest: true,
            existingRequests: existingRequests);
    }
}