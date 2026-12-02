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

    public Task<List<HolidayTransaction>> GetByEarningIds(List<Guid> earningIds, DateOnly date)
    {
        throw new NotImplementedException();
    }
}