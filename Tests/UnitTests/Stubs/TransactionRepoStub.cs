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

    public Task<List<HolidayTransaction>> GetByEarningIds(List<Guid> earningIds, DateOnly date)
    {
        throw new NotImplementedException();
    }

    public Task<int> UpdateReservedTransactionsForRequests(List<Guid> requestIds, DateOnly transactionDate)
    {
        throw new NotImplementedException();
    }
}