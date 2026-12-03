using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;

namespace Service.HolidayServices;

/**
 * Transfers up to one week of Week1_5 holiday to the next period.
 */
public class TransferService (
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
    private async Task<List<Remaining>> GetRemaining(HolidayAccount account, DateOnly today)
    {
        var earnings = await earningRepo.GetEarningsByUserAndAccount(account.UserId, account.Id);
        var transactions = await transactionRepo.GetByAccount(account.Id);

        return earnings
            .Where(e => e.EarnedDate <= today && e.ExpiryDate >= today)
            .Select(e => new Remaining(e, e.EarnedHours + transactions
                .Where(t => t.HolidayEarningId == e.Id
                            && t.TransactionType != HolidayTransactionType.Earned
                            && (t.TransactionDate <= today
                                || t.TransactionType == HolidayTransactionType.Reserved))
                .Sum(t => t.AmountHours)))
            .Where(r => r.Hours > 0)
            .ToList();
    }
    
    // A day is the average work day, so 5 days is one full work week
    private async Task<(decimal HoursPerDay, int WorkDays)> GetWorkWeek(string userId, DateOnly date)
    {
        var s = await workScheduleService.GetEffective(userId, date);

        var hours = new[] { s.Monday, s.Tuesday, s.Wednesday, s.Thursday, s.Friday };
        var workDays = hours.Count(h => h > 0);

        return (hours.Sum() / workDays, workDays);
    }

    
}