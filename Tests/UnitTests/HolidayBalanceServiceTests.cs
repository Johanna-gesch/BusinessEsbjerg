
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Entities.HolidayTracking.WorkSchedule;
using Service.HolidayServices;
using Service.HolidayServices.Earnings;
using Tests.UnitTests.Stubs;

namespace Tests.UnitTests;

public class HolidayBalanceServiceTests
{
    private const string UserId = "test-user";
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _earningId = Guid.NewGuid();

    private readonly DateOnly _today =
        DateOnly.FromDateTime(DateTime.Today);

    private readonly AccountRepoStub _accountRepo;
    private readonly EarningRepoStub _earningRepo;
    private readonly TransactionRepoStub _transactionRepo;
    private readonly WorkScheduleRepoStub _workScheduleRepo;

    private readonly HolidayBalanceService _service;

    public HolidayBalanceServiceTests()
    {
        _accountRepo = new AccountRepoStub();
        _earningRepo = new EarningRepoStub();
        _transactionRepo = new TransactionRepoStub();
        _workScheduleRepo = new WorkScheduleRepoStub();
        var userRepo = new UserRepoStub();

        var workScheduleService = new WorkScheduleService(
            _workScheduleRepo,
            userRepo);

        var earningService = new EarningService(
            new EarningCalculator(),
            _earningRepo,
            _accountRepo,
            userRepo,
            _workScheduleRepo);

        _service = new HolidayBalanceService(
            _earningRepo,
            _transactionRepo,
            _accountRepo,
            workScheduleService,
            earningService,
            userRepo);
    }

    [Fact]
    public async Task GetAvailableBalance_IncludesFutureReservations()
    {
        // Arrange
        var futureDate = _today.AddDays(7);

        _accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = _accountId,
            UserId = UserId,
            Type = HolidayType.Week1_5
        });

        _earningRepo.AddEarning(new HolidayEarning
        {
            Id = _earningId,
            HolidayAccountId = _accountId,
            UserId = UserId,
            EarnedDate = _today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = _today.AddYears(1)
        });

        _transactionRepo.Transactions.Add(new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = _accountId,
            HolidayEarningId = _earningId,
            AmountHours = -10,
            TransactionDate = futureDate,
            TransactionType = HolidayTransactionType.Reserved
        });

        // Act
        var balance = await _service.GetAvailableBalance(
            _accountId,
            _today);

        // Assert
        Assert.Equal(27m, balance);
    }
    
    [Fact]
    public async Task GetProjectedBalance_BeforeReservationDate()
    {
        // Arrange
        var reservationDate = _today.AddDays(7);

        ArrangeProjectedBalanceData(reservationDate);

        // Act
        var balance = await _service.GetProjectedBalance(
            _accountId,
            _today);

        // Assert
        Assert.Equal(37m, balance);
    }

    [Fact]
    public async Task GetProjectedBalance_OnReservationDate()
    {
        // Arrange
        var reservationDate = _today.AddDays(7);

        ArrangeProjectedBalanceData(reservationDate);

        // Act
        var balance = await _service.GetProjectedBalance(
            _accountId,
            reservationDate);

        // Assert
        Assert.Equal(27m, balance);
    }

    
    [Fact]
    public async Task GetAvailableBalance_AfterReservationConversion()
    {
        // Arrange
        var holidayStartDate = _today.AddDays(7);

        _accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = _accountId,
            UserId = UserId,
            Type = HolidayType.Week1_5
        });

        _earningRepo.AddEarning(new HolidayEarning
        {
            Id = _earningId,
            HolidayAccountId = _accountId,
            UserId = UserId,
            EarnedDate = _today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = _today.AddYears(1)
        });

        var transaction = new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = _accountId,
            HolidayEarningId = _earningId,
            AmountHours = -10,
            TransactionDate = holidayStartDate,
            TransactionType = HolidayTransactionType.Reserved
        };

        _transactionRepo.Transactions.Add(transaction);

        // Simulate the background service converting the reservation.
        transaction.TransactionType = HolidayTransactionType.Used;

        // Act
        var balance = await _service.GetAvailableBalance(
            _accountId,
            holidayStartDate);

        // Assert
        Assert.Equal(27m, balance);
    }

    #region Helper methods

     private void ArrangeProjectedBalanceData(DateOnly reservationDate)
    {
        // Create account
        _accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = _accountId,
            UserId = UserId,
            Type = HolidayType.Week1_5
        });

        // Create existing earnings
        _earningRepo.AddEarning(new HolidayEarning
        {
            Id = _earningId,
            HolidayAccountId = _accountId,
            UserId = UserId,
            EarnedDate = _today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = _today.AddYears(1)
        });

        // Add zero-hour earnings for each month in the
        // projection period so EarningService doesn't
        // calculate additional projected earnings.
        var monthStart = new DateOnly(_today.Year, _today.Month, 1);
        var lastMonth = new DateOnly(
            reservationDate.Year,
            reservationDate.Month,
            1);

        while (monthStart <= lastMonth)
        {
            _earningRepo.AddEarning(new HolidayEarning
            {
                Id = Guid.NewGuid(),
                HolidayAccountId = _accountId,
                UserId = UserId,
                EarnedDate = monthStart,
                EarnedHours = 0,
                ExpiryDate = monthStart.AddYears(1)
            });

            monthStart = monthStart.AddMonths(1);
        }

        // EarningService requires schedule history
        _workScheduleRepo.History.Add(new WorkScheduleHistory
        {
            Id = Guid.NewGuid(),
            UserId = UserId,
            EffectiveFrom = _today.AddYears(-1),
            MondayHours = 7.4m,
            TuesdayHours = 7.4m,
            WednesdayHours = 7.4m,
            ThursdayHours = 7.4m,
            FridayHours = 7.4m
        });

        // Create future reservation
        _transactionRepo.Transactions.Add(new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = _accountId,
            HolidayEarningId = _earningId,
            AmountHours = -10,
            TransactionDate = reservationDate,
            TransactionType = HolidayTransactionType.Reserved
        });
    }

    #endregion
}
