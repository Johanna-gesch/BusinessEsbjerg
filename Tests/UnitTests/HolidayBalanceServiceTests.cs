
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
    private readonly string userId = "test-user";
    private readonly Guid accountId = Guid.NewGuid();
    private readonly Guid earningId = Guid.NewGuid();

    private readonly DateOnly today =
        DateOnly.FromDateTime(DateTime.Today);

    private readonly AccountRepoStub accountRepo;
    private readonly EarningRepoStub earningRepo;
    private readonly TransactionRepoStub transactionRepo;
    private readonly WorkScheduleRepoStub workScheduleRepo;
    private readonly UserRepoStub userRepo;

    private readonly HolidayBalanceService service;

    public HolidayBalanceServiceTests()
    {
        accountRepo = new AccountRepoStub();
        earningRepo = new EarningRepoStub();
        transactionRepo = new TransactionRepoStub();
        workScheduleRepo = new WorkScheduleRepoStub();
        userRepo = new UserRepoStub();

        var workScheduleService = new WorkScheduleService(
            workScheduleRepo,
            userRepo);

        var earningService = new EarningService(
            new EarningCalculator(),
            earningRepo,
            accountRepo,
            userRepo,
            workScheduleRepo);

        service = new HolidayBalanceService(
            earningRepo,
            transactionRepo,
            accountRepo,
            workScheduleService,
            earningService);
    }

    [Fact]
    public async Task GetAvailableBalance_IncludesFutureReservations()
    {
        // Arrange
        var futureDate = today.AddDays(7);

        accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = accountId,
            UserId = userId,
            Type = HolidayType.Week1_5
        });

        earningRepo.AddEarning(new HolidayEarning
        {
            Id = earningId,
            HolidayAccountId = accountId,
            UserId = userId,
            EarnedDate = today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = today.AddYears(1)
        });

        transactionRepo.Transactions.Add(new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = accountId,
            HolidayEarningId = earningId,
            AmountHours = -10,
            TransactionDate = futureDate,
            TransactionType = HolidayTransactionType.Reserved
        });

        // Act
        var balance = await service.GetAvailableBalance(
            accountId,
            today);

        // Assert
        Assert.Equal(27m, balance);
    }
    
    [Fact]
    public async Task GetProjectedBalance_BeforeReservationDate()
    {
        // Arrange
        var reservationDate = today.AddDays(7);

        ArrangeProjectedBalanceData(reservationDate);

        // Act
        var balance = await service.GetProjectedBalance(
            accountId,
            today);

        // Assert
        Assert.Equal(37m, balance);
    }

    [Fact]
    public async Task GetProjectedBalance_OnReservationDate()
    {
        // Arrange
        var reservationDate = today.AddDays(7);

        ArrangeProjectedBalanceData(reservationDate);

        // Act
        var balance = await service.GetProjectedBalance(
            accountId,
            reservationDate);

        // Assert
        Assert.Equal(27m, balance);
    }

    
    [Fact]
    public async Task GetAvailableBalance_AfterReservationConversion()
    {
        // Arrange
        var holidayStartDate = today.AddDays(7);

        accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = accountId,
            UserId = userId,
            Type = HolidayType.Week1_5
        });

        earningRepo.AddEarning(new HolidayEarning
        {
            Id = earningId,
            HolidayAccountId = accountId,
            UserId = userId,
            EarnedDate = today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = today.AddYears(1)
        });

        var transaction = new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = accountId,
            HolidayEarningId = earningId,
            AmountHours = -10,
            TransactionDate = holidayStartDate,
            TransactionType = HolidayTransactionType.Reserved
        };

        transactionRepo.Transactions.Add(transaction);

        // Simulate the background service converting the reservation.
        transaction.TransactionType = HolidayTransactionType.Used;

        // Act
        var balance = await service.GetAvailableBalance(
            accountId,
            holidayStartDate);

        // Assert
        Assert.Equal(27m, balance);
    }

    #region Helper methods

     private void ArrangeProjectedBalanceData(DateOnly reservationDate)
    {
        // Create account
        accountRepo.Accounts.Add(new HolidayAccount
        {
            Id = accountId,
            UserId = userId,
            Type = HolidayType.Week1_5
        });

        // Create existing earnings
        earningRepo.AddEarning(new HolidayEarning
        {
            Id = earningId,
            HolidayAccountId = accountId,
            UserId = userId,
            EarnedDate = today.AddMonths(-1),
            EarnedHours = 37,
            ExpiryDate = today.AddYears(1)
        });

        // Add zero-hour earnings for each month in the
        // projection period so EarningService doesn't
        // calculate additional projected earnings.
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var lastMonth = new DateOnly(
            reservationDate.Year,
            reservationDate.Month,
            1);

        while (monthStart <= lastMonth)
        {
            earningRepo.AddEarning(new HolidayEarning
            {
                Id = Guid.NewGuid(),
                HolidayAccountId = accountId,
                UserId = userId,
                EarnedDate = monthStart,
                EarnedHours = 0,
                ExpiryDate = monthStart.AddYears(1)
            });

            monthStart = monthStart.AddMonths(1);
        }

        // EarningService requires schedule history
        workScheduleRepo.History.Add(new WorkScheduleHistory
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EffectiveFrom = today.AddYears(-1),
            MondayHours = 7.4m,
            TuesdayHours = 7.4m,
            WednesdayHours = 7.4m,
            ThursdayHours = 7.4m,
            FridayHours = 7.4m
        });

        // Create future reservation
        transactionRepo.Transactions.Add(new HolidayTransaction
        {
            Id = Guid.NewGuid(),
            HolidayAccountId = accountId,
            HolidayEarningId = earningId,
            AmountHours = -10,
            TransactionDate = reservationDate,
            TransactionType = HolidayTransactionType.Reserved
        });
    }

    #endregion
}
