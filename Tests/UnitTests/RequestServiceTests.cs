using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Entities.HolidayTracking.WorkSchedule;
using Infra.Entities.Users;
using Service.DTOs.RequestDTOs;
using Service.HolidayServices;
using Service.HolidayServices.Earnings;
using Tests.UnitTests.Stubs;

namespace Tests.UnitTests;

public class RequestServiceTests
{
    private readonly RequestService _requestService;

    private readonly RequestRepoStub _repoStub = new();
    private readonly WorkScheduleRepoStub _scheduleRepoStub = new();
    private readonly UserRepoStub _userRepoStub = new();
    private readonly CalendarDayRepoStub _calendarDayRepoStub = new();
    private readonly EarningRepoStub _earningRepoStub = new();
    private readonly AccountRepoStub _accountRepoStub = new();
    private readonly TransactionRepoStub _transactionRepoStub = new();
    private readonly UnitOfWorkStub _unitOfWorkStub = new();

    private readonly HolidayBalanceService _balanceService;

    public RequestServiceTests()
    {
        var workScheduleService = new WorkScheduleService(
            _scheduleRepoStub,
            _userRepoStub);

        var calendarDayService = new CalendarDayService(
            _calendarDayRepoStub);

        var earningService = new EarningService(
            new EarningCalculator(),
            _earningRepoStub,
            _accountRepoStub,
            _userRepoStub,
            _scheduleRepoStub);

        _balanceService = new HolidayBalanceService(
            _earningRepoStub,
            _transactionRepoStub,
            _accountRepoStub,
            workScheduleService,
            earningService,
            _userRepoStub,
            _repoStub);

        _requestService = new RequestService(
            _repoStub,
            workScheduleService,
            _balanceService,
            calendarDayService,
            _transactionRepoStub,
            _userRepoStub,
            _accountRepoStub,
            _unitOfWorkStub);
    }

    // *---* CREATE TESTS *---* //

    #region Create Tests

    [Fact]
    public async Task Insert_ValidRequest_RequestIsCreated()
    {
        // Arrange
        var userId = "user123";
        var account = await AddAccount(userId, HolidayType.Week1_5);

        var dto = new CreateRequestDto
        {
            HolidayAccountId = account.Id,
            StartDate = new DateOnly(2027, 8, 31),
            EndDate = new DateOnly(2027, 9, 7),
        };

        // Act
        await _requestService.CreateRequestAsync(dto, userId);

        // Assert
        var requests = await _repoStub.GetAll();

        var createdRequest = Assert.Single(requests);

        Assert.Equal(userId, createdRequest.UserId);
        Assert.Equal(dto.StartDate, createdRequest.StartDate);
        Assert.Equal(dto.EndDate, createdRequest.EndDate);
        Assert.Equal(HolidayRequestStatus.Pending, createdRequest.Status);
        Assert.NotEqual(Guid.Empty, createdRequest.Id);
    }

    [Fact]
    public async Task Insert_EndDateBeforeStartDate_ThrowsException()
    {
        // Arrange
        var userId = "user123";

        var dto = new CreateRequestDto
        {
            StartDate = new DateOnly(2027, 9, 7),
            EndDate = new DateOnly(2027, 8, 31),
        };

        // Act and assert
        await Assert.ThrowsAsync<ValidationException>(() => _requestService.CreateRequestAsync(dto, userId));
    }

    [Fact]
    public async Task Insert_EmptyUserId_ThrowsException()
    {
        // Arrange
        var dto = new CreateRequestDto
        {
            StartDate = new DateOnly(2027, 8, 31),
            EndDate = new DateOnly(2027, 9, 7)
        };

        // Act and Assert
        await Assert.ThrowsAsync<ValidationException>(() => _requestService.CreateRequestAsync(dto, ""));
    }

    #endregion

    // *---* READ TESTS *---* //

    #region Read Tests

    [Fact]
    public async Task GetById_ExistingRequest_ReturnsRequest()
    {
        // Arrange
        var request = CreateRequest();

        await _repoStub.Insert(request);

        // Act 
        var result = await _requestService.GetById(request.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(request.Id, result.Id);
        Assert.Equal(request.UserId, result.UserId);
        Assert.Equal(request.StartDate, result.StartDate);
        Assert.Equal(request.EndDate, result.EndDate);
    }

    [Fact]
    public async Task GetById_EmptyId_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _requestService.GetById(Guid.Empty));
    }
    
    [Fact]
    public async Task GetAllRequests_ReturnsUsernameInsteadOfUserId()
    {
        await _userRepoStub.Insert(new User { UserId = "user123", Username = "Malthe" });
        await _repoStub.Insert(CreateRequest()); // CreateRequest uses UserId "user123"

        var result = await _requestService.GetAllRequests();

        Assert.Equal("Malthe", Assert.Single(result).UserName);
    }
    
    [Fact]
    public async Task GetAllRequests_PendingFirst_ThenNewestFirst()
    {
        var approvedNew = CreateRequest();
        approvedNew.Status = HolidayRequestStatus.Approved;
        approvedNew.CreatedAt = new DateTime(2026, 11, 20);

        var pendingOld = CreateRequest();
        pendingOld.CreatedAt = new DateTime(2026, 11, 1);

        var rejectedOld = CreateRequest();
        rejectedOld.Status = HolidayRequestStatus.Rejected;
        rejectedOld.CreatedAt = new DateTime(2026, 11, 10);

        var pendingNew = CreateRequest();
        pendingNew.CreatedAt = new DateTime(2026, 11, 15);

        // Insert in a mixed order on purpose
        await _repoStub.Insert(approvedNew);
        await _repoStub.Insert(pendingOld);
        await _repoStub.Insert(rejectedOld);
        await _repoStub.Insert(pendingNew);

        var result = await _requestService.GetAllRequests();

        var expected = new List<Guid> { pendingNew.Id, pendingOld.Id, approvedNew.Id, rejectedOld.Id };
        Assert.Equal(expected, result.Select(r => r.Id).ToList());
    }

    #endregion


    // *---* UPDATE TESTS *---* //

    #region Update Tests
    
    [Fact]
    public async Task ApproveRequest_WithSufficientBalance_UsesOnlySelectedAccount()
    {
        // Arrange
        var userId = "user123";

        var startDate = new DateOnly(2027, 9, 6);
        var endDate = new DateOnly(2027, 9, 10);

        var (selectedAccount, otherAccount) =
            await AddApprovalTestData(userId, 40m, 100m);

        var request = CreateRequest();
        request.UserId = userId;
        request.HolidayAccountId = selectedAccount.Id;
        request.StartDate = startDate;
        request.EndDate = endDate;

        await _repoStub.Insert(request);

        // Act
        await _requestService.UpdateRequestStatusAsync(
            request.Id,
            HolidayRequestStatus.Approved);

        // Assert
        var updatedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Approved, updatedRequest.Status);

        var createdTransactions = _transactionRepoStub.Transactions
            .Where(t => t.HolidayRequestId == request.Id)
            .ToList();

        Assert.NotEmpty(createdTransactions);

        Assert.All(createdTransactions, transaction =>
        {
            Assert.Equal(selectedAccount.Id, transaction.HolidayAccountId);
            Assert.Equal(HolidayTransactionType.Reserved, transaction.TransactionType);
            Assert.True(transaction.AmountHours < 0);
            Assert.Equal(request.Id, transaction.HolidayRequestId);
        });

        Assert.Equal(-37m, createdTransactions.Sum(t => t.AmountHours));

        // The other account must not have been used.
        Assert.DoesNotContain(
            createdTransactions,
            t => t.HolidayAccountId == otherAccount.Id);

        Assert.True(_unitOfWorkStub.TransactionStarted);
        Assert.True(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);
    }
    
    /**
     * This test ensures that the debt check happens before the transaction begins.
     * The request isn't approved, nor is it cancelled.
     * It remains pending.
     */
    [Fact]
    public async Task ApproveRequest_InsufficientBalanceAndDebtNotAllowed_ThrowsValidationException()
    {
        // Arrange
        var userId = "user123";

        var startDate = new DateOnly(2027, 9, 6);
        var endDate = new DateOnly(2027, 9, 17);

        var (selectedAccount, otherAccount) =
            await AddApprovalTestData(userId, 10m, 100m);

        var request = CreateRequest();
        request.UserId = userId;
        request.HolidayAccountId = selectedAccount.Id;
        request.StartDate = startDate;
        request.EndDate = endDate;

        await _repoStub.Insert(request);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() =>
            _requestService.UpdateRequestStatusAsync(
                request.Id,
                HolidayRequestStatus.Approved));

        // The request should still be pending.
        var unchangedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(unchangedRequest);
        Assert.Equal(HolidayRequestStatus.Pending, unchangedRequest.Status);

        // No transactions should have been created.
        Assert.Empty(_transactionRepoStub.Transactions);

        // No database transaction should have been started.
        Assert.False(_unitOfWorkStub.TransactionStarted);
        Assert.False(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);

        // The other account's balance must not make the request approvable.
        Assert.NotEqual(selectedAccount.Id, otherAccount.Id);
    }
    
    [Fact]
    public async Task ApproveRequest_ExistingApprovedRequestMakesBalanceNegative_ThrowsValidationException()
    {
        // Arrange
        var userId = "user123";
        var year = DateTime.Today.Year + 1;

        await AddApprovalTestData(userId);

        var existingRequest = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartDate = new DateOnly(year, 9, 1),
            EndDate = new DateOnly(year + 1, 8, 29),
            CreatedAt = DateTime.UtcNow,
            Status = HolidayRequestStatus.Approved
        };

        await _repoStub.Insert(existingRequest);

        var currentRequest = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartDate = new DateOnly(year + 1, 8, 30),
            EndDate = new DateOnly(year + 1, 8, 30),
            CreatedAt = DateTime.UtcNow,
            Status = HolidayRequestStatus.Pending
        };

        await _repoStub.Insert(currentRequest);

        // Act
        await Assert.ThrowsAsync<ValidationException>(() =>
            _requestService.UpdateRequestStatusAsync(
                currentRequest.Id,
                HolidayRequestStatus.Approved));

        // Assert
        var unchangedRequest = await _repoStub.GetById(currentRequest.Id);

        Assert.NotNull(unchangedRequest);
        Assert.Equal(HolidayRequestStatus.Pending, unchangedRequest.Status);

        Assert.Empty(_transactionRepoStub.Transactions);
        Assert.False(_unitOfWorkStub.TransactionStarted);
        Assert.False(_unitOfWorkStub.TransactionCommitted);
    }
    
    [Fact]
    public async Task ApproveRequest_NonApprovedRequestsAreIgnored_ApprovesRequest()
    {
        // Arrange
        var userId = "user123";
        var year = DateTime.Today.Year + 1;

        var (selectedAccount, _) = await AddApprovalTestData(userId);

        var statuses = new[]
        {
            HolidayRequestStatus.Pending,
            HolidayRequestStatus.Rejected,
            HolidayRequestStatus.Cancelled
        };

        foreach (var status in statuses)
        {
            await _repoStub.Insert(new HolidayRequest
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                StartDate = new DateOnly(year, 9, 1),
                EndDate = new DateOnly(year + 1, 8, 29),
                CreatedAt = DateTime.UtcNow,
                Status = status
            });
        }

        var currentRequest = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = selectedAccount.Id,
            StartDate = new DateOnly(year + 1, 8, 30),
            EndDate = new DateOnly(year + 1, 8, 30),
            CreatedAt = DateTime.UtcNow,
            Status = HolidayRequestStatus.Pending
        };

        await _repoStub.Insert(currentRequest);

        // Act
        await _requestService.UpdateRequestStatusAsync(
            currentRequest.Id,
            HolidayRequestStatus.Approved);

        // Assert
        var updatedRequest = await _repoStub.GetById(currentRequest.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Approved, updatedRequest.Status);

        Assert.True(_unitOfWorkStub.TransactionStarted);
        Assert.True(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);
    }
    
    [Fact]
    public async Task ApproveRequest_CrossesAugust31_ChecksBothHolidayYears()
    {
        // Arrange
        var userId = "user123";
        var year = DateTime.Today.Year + 1;

        var (selectedAccount, otherAccount) =
            await AddApprovalTestData(userId);

        var request = new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = selectedAccount.Id,
            StartDate = new DateOnly(year, 8, 30),
            EndDate = new DateOnly(year, 9, 3),
            CreatedAt = DateTime.UtcNow,
            Status = HolidayRequestStatus.Pending
        };

        await _repoStub.Insert(request);

        // Act
        await _requestService.UpdateRequestStatusAsync(
            request.Id,
            HolidayRequestStatus.Approved);

        // Assert
        var updatedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Approved, updatedRequest.Status);

        Assert.True(_unitOfWorkStub.TransactionStarted);
        Assert.True(_unitOfWorkStub.TransactionCommitted);
    }

    [Fact]
    public async Task Update_ValidRequest_StatusIsRejected()
    {
        // Arrange
        var request = CreateRequest();
        await _repoStub.Insert(request);

        // Act
        await _requestService.UpdateRequestStatusAsync(
            request.Id,
            HolidayRequestStatus.Rejected,
            "Not enough staff that week");

        // Assert
        var updatedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Rejected, updatedRequest.Status);
    }
    
    [Fact]
    public async Task Update_RejectWithReason_SavesTrimmedReason()
    {
        var request = CreateRequest();
        await _repoStub.Insert(request);

        await _requestService.UpdateRequestStatusAsync(
            request.Id, HolidayRequestStatus.Rejected, "  Too many people are off  ");

        var updated = await _repoStub.GetById(request.Id);
        Assert.Equal("Too many people are off", updated!.RejectionReason);
    }
    
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_RejectWithoutReason_ThrowsAndStaysPending(string? reason)
    {
        var request = CreateRequest();
        await _repoStub.Insert(request);

        await Assert.ThrowsAsync<ValidationException>(() =>
            _requestService.UpdateRequestStatusAsync(
                request.Id, HolidayRequestStatus.Rejected, reason));

        var unchanged = await _repoStub.GetById(request.Id);
        Assert.Equal(HolidayRequestStatus.Pending, unchanged!.Status);
    }
    
    [Fact]
    public async Task Update_RejectWithTooLongReason_ThrowsValidationException()
    {
        var request = CreateRequest();
        await _repoStub.Insert(request);

        await Assert.ThrowsAsync<ValidationException>(() =>
            _requestService.UpdateRequestStatusAsync(
                request.Id, HolidayRequestStatus.Rejected, new string('x', 256)));
    }

    [Fact]
    public async Task Update_AlreadyApprovedRequest_ThrowsValidationException()
    {
        // Arrange
        var request = CreateRequest();
        request.Status = HolidayRequestStatus.Approved;

        await _repoStub.Insert(request);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _requestService.UpdateRequestStatusAsync(
            request.Id,
            HolidayRequestStatus.Rejected));
    }

    [Fact]
    public async Task CancelRequest_OwnRequest_StatusIsCancelled()
    {
        // Arrange
        var userId = "user123";
        var request = CreateRequest();

        request.UserId = userId;
        await _repoStub.Insert(request);

        // Act
        await _requestService.CancelRequestAsync(
            request.Id,
            userId);

        // Assert
        var updatedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(
            HolidayRequestStatus.Cancelled,
            updatedRequest.Status);
    }

    [Fact]
    public async Task CancelRequest_OtherUsersRequest_ThrowsValidationException()
    {
        // Arrange
        var request = CreateRequest();
        request.UserId = "user123";

        await _repoStub.Insert(request);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _requestService.CancelRequestAsync(
            request.Id,
            "user456"));
    }
    
    [Fact]
    public async Task CancelRequest_ApprovedFutureRequest_StatusIsCancelled()
    {
        // Arrange
        var userId = "user123";
        var request = CreateRequest();

        request.UserId = userId;
        request.Status = HolidayRequestStatus.Approved;
        request.StartDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        request.EndDate = request.StartDate.AddDays(1);

        await _repoStub.Insert(request);

        // Act
        await _requestService.CancelRequestAsync(request.Id, userId);

        // Assert
        var updatedRequest = await _repoStub.GetById(request.Id);

        Assert.NotNull(updatedRequest);
        Assert.Equal(HolidayRequestStatus.Cancelled, updatedRequest.Status);
    }
    
    [Fact]
    public async Task CancelRequest_ApprovedFutureRequest_CreatesReversalTransactions()
    {
        // Arrange
        var userId = "user123";
        var request = CreateRequest();

        request.UserId = userId;
        request.Status = HolidayRequestStatus.Approved;
        request.StartDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        request.EndDate = request.StartDate.AddDays(1);

        await _repoStub.Insert(request);

        var accountId = Guid.NewGuid();
        var earningId = Guid.NewGuid();

        _transactionRepoStub.Transactions.Add(new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = accountId,
            HolidayEarningId = earningId,
            HolidayRequestId = request.Id,
            AmountHours = -10m,
            TransactionType = HolidayTransactionType.Reserved,
            TransactionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow)
        });

        // Act
        await _requestService.CancelRequestAsync(request.Id, userId);

        // Assert
        var reversal = Assert.Single(_transactionRepoStub.Transactions, t =>
                t.TransactionType == HolidayTransactionType.Adjustment);

        Assert.Equal(accountId, reversal.HolidayAccountId);
        Assert.Equal(earningId, reversal.HolidayEarningId);
        Assert.Equal(request.Id, reversal.HolidayRequestId);
        Assert.Equal(10m, reversal.AmountHours);
        Assert.Equal(
            HolidayRequestStatus.Cancelled,
            request.Status);

        Assert.Equal(
            -10m,
            _transactionRepoStub.Transactions.Single(t =>
                t.TransactionType == HolidayTransactionType.Reserved).AmountHours);
    }
    
    [Fact]
    public async Task CancelRequest_ApprovedRequestAlreadyStarted_ThrowsValidationException()
    {
        // Arrange
        var userId = "user123";
        var request = CreateRequest();

        request.UserId = userId;
        request.Status = HolidayRequestStatus.Approved;
        request.StartDate = DateOnly.FromDateTime(DateTime.UtcNow);
        request.EndDate = request.StartDate.AddDays(1);

        await _repoStub.Insert(request);

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() =>
            _requestService.CancelRequestAsync(request.Id, userId));
    }

    #endregion

    private static HolidayRequest CreateRequest()
    {
        return new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = "user123",
            StartDate = new DateOnly(2027, 8, 31),
            EndDate = new DateOnly(2027, 9, 7),
            CreatedAt = DateTime.UtcNow,
            Status = HolidayRequestStatus.Pending
        };
    }
    
    private async Task<(HolidayAccount SelectedAccount, HolidayAccount OtherAccount)>
    AddApprovalTestData(
        string userId,
        decimal selectedAccountHours = 40m,
        decimal otherAccountHours = 0m)
{
    var schedule = new WorkSchedule
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        EffectiveFrom = new DateOnly(DateTime.Today.Year - 1, 1, 1),
        MondayHours = 7.4m,
        TuesdayHours = 7.4m,
        WednesdayHours = 7.4m,
        ThursdayHours = 7.4m,
        FridayHours = 7.4m
    };

    _scheduleRepoStub.Current.Add(schedule);

    _scheduleRepoStub.History.Add(new WorkScheduleHistory
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        EffectiveFrom = schedule.EffectiveFrom,
        MondayHours = 7.4m,
        TuesdayHours = 7.4m,
        WednesdayHours = 7.4m,
        ThursdayHours = 7.4m,
        FridayHours = 7.4m
    });

    var selectedAccount = new HolidayAccount
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Type = HolidayType.Week1_5
    };

    var otherAccount = new HolidayAccount
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Type = HolidayType.Week6
    };

    await _accountRepoStub.InsertAsync(selectedAccount);
    await _accountRepoStub.InsertAsync(otherAccount);

    var earnings = new List<HolidayEarning>();

    if (selectedAccountHours > 0)
    {
        earnings.Add(new HolidayEarning
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = selectedAccount.Id,
            EarnedDate = new DateOnly(DateTime.Today.Year - 1, 1, 1),
            EarnedHours = selectedAccountHours,
            EarnedDays = 0m,
            ExpiryDate = new DateOnly(2099, 12, 31)
        });
    }

    if (otherAccountHours > 0)
    {
        earnings.Add(new HolidayEarning
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            HolidayAccountId = otherAccount.Id,
            EarnedDate = new DateOnly(DateTime.Today.Year - 1, 1, 1),
            EarnedHours = otherAccountHours,
            EarnedDays = 0m,
            ExpiryDate = new DateOnly(2099, 12, 31)
        });
    }

    if (earnings.Count > 0)
        await _earningRepoStub.SaveEarningsTransaction(earnings);

    return (selectedAccount, otherAccount);
}
    
    private async Task<HolidayAccount> AddAccount(
        string userId,
        HolidayType type)
    {
        var account = new HolidayAccount
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Type = type
        };

        await _accountRepoStub.InsertAsync(account);

        return account;
    }
}