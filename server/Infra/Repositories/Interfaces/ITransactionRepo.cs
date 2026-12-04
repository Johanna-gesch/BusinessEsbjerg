using Infra.Entities.HolidayTracking.Transactions;

namespace Infra.Repositories.Interfaces;

public interface ITransactionRepo
{
    Task<List<HolidayTransaction>> GetByAccount(Guid accountId);

    Task Insert(HolidayTransaction transaction);

    Task<List<HolidayTransaction>> GetByRequestId(Guid requestId);

    Task Update(HolidayTransaction transaction);
    
    Task<List<HolidayTransaction>> GetByEarningIds(
        List<Guid> earningIds,
        DateOnly date);
    
    Task<int> UpdateReservedTransactionsForRequests(
        List<Guid> requestIds,
        DateOnly transactionDate);
    
    Task<List<HolidayTransaction>> GetReservedByRequestId(Guid requestId);
    
    Task InsertMany(IEnumerable<HolidayTransaction> transactions);

    Task<List<HolidayTransaction>> GetByRequestIds(List<Guid> requestIds);
}
