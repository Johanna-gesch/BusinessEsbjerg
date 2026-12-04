using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;

namespace Tests.UnitTests.Stubs;

public class TransactionRepoStub : ITransactionRepo
{
    public List<HolidayTransaction> Transactions { get; } = new();

    public async Task<List<HolidayTransaction>> GetByAccount(Guid accountId)
    {
        return await Task.FromResult(
            Transactions
                .Where(t => t.HolidayAccountId == accountId)
                .ToList());
    }

    public Task Insert(HolidayTransaction transaction)
    {
        Transactions.Add(transaction);
        return Task.CompletedTask;
    }

    public async Task<List<HolidayTransaction>> GetByRequestId(Guid requestId)
    {
        return await Task.FromResult(
            Transactions
                .Where(t => t.HolidayRequestId == requestId)
                .ToList());
    }

    public Task Update(HolidayTransaction transaction)
    {
        var existing = Transactions.SingleOrDefault(
            t => t.Id == transaction.Id);

        if (existing == null)
            throw new InvalidOperationException("Transaction not found.");

        existing.HolidayAccountId = transaction.HolidayAccountId;
        existing.HolidayEarningId = transaction.HolidayEarningId;
        existing.HolidayRequestId = transaction.HolidayRequestId;
        existing.AmountHours = transaction.AmountHours;
        existing.TransactionDate = transaction.TransactionDate;
        existing.TransactionType = transaction.TransactionType;
        existing.Description = transaction.Description;

        return Task.CompletedTask;
    }

    public Task<List<HolidayTransaction>> GetByEarningIds(
        List<Guid> earningIds,
        DateOnly date)
    {
        return Task.FromResult(new List<HolidayTransaction>());
    }

    public Task<int> UpdateReservedTransactionsForRequests(
        List<Guid> requestIds,
        DateOnly transactionDate)
    {
        var transactionsToUpdate = Transactions
            .Where(t =>
                t.HolidayRequestId.HasValue &&
                requestIds.Contains(t.HolidayRequestId.Value) &&
                t.TransactionType == HolidayTransactionType.Reserved &&
                t.AmountHours < 0)
            .ToList();

        foreach (var transaction in transactionsToUpdate)
        {
            transaction.TransactionType = HolidayTransactionType.Used;
            transaction.TransactionDate = transactionDate;
        }

        return Task.FromResult(transactionsToUpdate.Count);
    }

    public Task<List<HolidayTransaction>> GetReservedByRequestId(Guid requestId)
    {
        var transactions = Transactions
            .Where(t =>
                t.HolidayRequestId == requestId &&
                t.TransactionType == HolidayTransactionType.Reserved &&
                t.AmountHours < 0)
            .ToList();
                
        return Task.FromResult(transactions);
    }
    
    
    public Task<List<HolidayTransaction>> GetByRequestIds(
        List<Guid> requestIds)
    {
        var transactions = Transactions
            .Where(t =>
                t.HolidayRequestId.HasValue &&
                requestIds.Contains(t.HolidayRequestId.Value))
            .ToList();

        return Task.FromResult(transactions);
    }
    
    public Task InsertMany(IEnumerable<HolidayTransaction> transactions)
    {
        Transactions.AddRange(transactions);
        return Task.CompletedTask;
    }
}
