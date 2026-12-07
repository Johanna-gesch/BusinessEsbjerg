using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Service.HolidayServices;
using Tests.UnitTests.Stubs;

namespace Tests.UnitTests;

public class ReservedTransactionServiceTests
{
    private readonly RequestRepoStub _requestRepoStub = new();
    private readonly TransactionRepoStub _transactionRepoStub = new();
    private readonly UnitOfWorkStub _unitOfWorkStub = new();

    private ReservedTransactionService CreateService()
    {
        return new ReservedTransactionService(
            _requestRepoStub,
            _transactionRepoStub,
            _unitOfWorkStub);
    }

    private static HolidayRequest CreateRequest(DateOnly startDate)
    {
        return new HolidayRequest
        {
            Id = Guid.NewGuid(),
            UserId = "user123",
            StartDate = startDate,
            EndDate = startDate.AddDays(4),
            Status = HolidayRequestStatus.Approved,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static HolidayTransaction CreateReservedTransaction(
        Guid requestId,
        DateOnly transactionDate)
    {
        return new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = Guid.NewGuid(),
            HolidayEarningId = Guid.NewGuid(),
            HolidayRequestId = requestId,
            AmountHours = -37m,
            TransactionDate = transactionDate,
            CreatedAt = transactionDate,
            TransactionType = HolidayTransactionType.Reserved,
            Description = "Holiday request"
        };
    }

    // --- CONVERSION TESTS --- //

    [Fact]
    public async Task ConvertStartedReservations_RequestStartsToday_ChangesReservedToUsed()
    {
        // Arrange
        var today = new DateOnly(2027, 9, 6);
        var request = CreateRequest(today);

        await _requestRepoStub.Insert(request);

        var transaction = CreateReservedTransaction(
            request.Id,
            today);

        _transactionRepoStub.Transactions.Add(transaction);

        var service = CreateService();

        // Act
        await service.ConvertStartedReservationsAsync(today);

        // Assert
        Assert.Equal(
            HolidayTransactionType.Used,
            transaction.TransactionType);

        Assert.Equal(today, transaction.TransactionDate);

        Assert.True(_unitOfWorkStub.TransactionStarted);
        Assert.True(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);
    }

    [Fact]
    public async Task ConvertStartedReservations_RequestStartsInFuture_RemainsReserved()
    {
        // Arrange
        var today = new DateOnly(2027, 9, 6);
        var startDate = today.AddDays(5);

        var request = CreateRequest(startDate);
        await _requestRepoStub.Insert(request);

        var transaction = CreateReservedTransaction(
            request.Id,
            today);

        _transactionRepoStub.Transactions.Add(transaction);

        var service = CreateService();

        // Act
        await service.ConvertStartedReservationsAsync(today);

        // Assert
        Assert.Equal(
            HolidayTransactionType.Reserved,
            transaction.TransactionType);

        Assert.False(_unitOfWorkStub.TransactionStarted);
        Assert.False(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);
    }

    [Fact]
    public async Task ConvertStartedReservations_RequestStartedInPast_ChangesReservedToUsed()
    {
        // Arrange
        var today = new DateOnly(2027, 9, 10);
        var startDate = today.AddDays(-4);

        var request = CreateRequest(startDate);
        await _requestRepoStub.Insert(request);

        var transaction = CreateReservedTransaction(
            request.Id,
            today);

        _transactionRepoStub.Transactions.Add(transaction);

        var service = CreateService();

        // Act
        await service.ConvertStartedReservationsAsync(today);

        // Assert
        Assert.Equal(
            HolidayTransactionType.Used,
            transaction.TransactionType);

        // The transaction date should be the actual holiday start date,
        // not the date the background service processed it.
        Assert.Equal(startDate, transaction.TransactionDate);

        Assert.True(_unitOfWorkStub.TransactionCommitted);
    }

    [Fact]
    public async Task ConvertStartedReservations_AlreadyConvertedTransaction_DoesNotConvertAgain()
    {
        // Arrange
        var today = new DateOnly(2027, 9, 6);
        var request = CreateRequest(today);

        await _requestRepoStub.Insert(request);

        var transaction = CreateReservedTransaction(
            request.Id,
            today);

        _transactionRepoStub.Transactions.Add(transaction);

        var service = CreateService();

        // Act
        await service.ConvertStartedReservationsAsync(today);
        await service.ConvertStartedReservationsAsync(today);

        // Assert
        Assert.Equal(
            HolidayTransactionType.Used,
            transaction.TransactionType);

        Assert.Single(_transactionRepoStub.Transactions);

        Assert.Equal(
            -37m,
            transaction.AmountHours);
    }

    [Fact]
    public async Task ConvertStartedReservations_NoReservations_DoesNotStartTransaction()
    {
        // Arrange
        var today = new DateOnly(2027, 9, 6);
        var request = CreateRequest(today);

        await _requestRepoStub.Insert(request);

        var service = CreateService();

        // Act
        await service.ConvertStartedReservationsAsync(today);

        // Assert
        Assert.Empty(_transactionRepoStub.Transactions);

        Assert.False(_unitOfWorkStub.TransactionStarted);
        Assert.False(_unitOfWorkStub.TransactionCommitted);
        Assert.False(_unitOfWorkStub.TransactionRolledBack);
    }
}