using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;
using LinqToDB;
using LinqToDB.Async;

namespace Infra.Repositories.HolidayRepos;


/**
 * Get and set transactions
 */
public class TransactionRepo(MyDatabaseConnection dc) : ITransactionRepo
{
    public async Task<List<HolidayTransaction>> GetByAccount(Guid accountId)
    {
        return await dc.GetTable<HolidayTransaction>()
            .Where(t => t.HolidayAccountId == accountId)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();
    }

    public async Task Insert(HolidayTransaction transaction)
    {
        await dc.InsertAsync(transaction);
    }

    public async Task<List<HolidayTransaction>> GetByRequestId(Guid requestId)
    {
        return await dc.GetTable<HolidayTransaction>()
            .Where(t => t.HolidayRequestId == requestId)
            .ToListAsync();
    }

    public async Task Update(HolidayTransaction transaction)
    {
        await dc.UpdateAsync(transaction);
    }
    
    public async Task<List<HolidayTransaction>> GetByEarningIds(
        List<Guid> earningIds,
        DateOnly date)
    {
        return await dc.HolidayTransactions
            .Where(t =>
                t.HolidayEarningId != null &&
                earningIds.Contains(t.HolidayEarningId.Value) &&
                (t.TransactionDate <= date ||
                 t.TransactionType == HolidayTransactionType.Reserved))
            .ToListAsync();
    }
    
    public async Task<int> UpdateReservedTransactionsForRequests(
        List<Guid> requestIds,
        DateOnly transactionDate)
    {
        return await dc.HolidayTransactions
            .Where(t =>
                t.HolidayRequestId != null &&
                requestIds.Contains(t.HolidayRequestId.Value) &&
                t.TransactionType == HolidayTransactionType.Reserved &&
                t.AmountHours < 0)
            .Set(t => t.TransactionType, HolidayTransactionType.Used)
            .Set(t => t.TransactionDate, transactionDate)
            .UpdateAsync();
    }
    
    public async Task<List<HolidayTransaction>> GetByRequestIds(
        List<Guid> requestIds)
    {
        if (requestIds.Count == 0)
            return new List<HolidayTransaction>();

        return await dc.HolidayTransactions
            .Where(t =>
                t.HolidayRequestId != null &&
                requestIds.Contains(t.HolidayRequestId.Value))
            .ToListAsync();
    }
}