using Infra.Entities.HolidayTracking.Transactions;

namespace Infra.Repositories.Interfaces;

public interface ITransactionRepo
{
    Task<List<HolidayTransaction>> GetByAccount(Guid accountId);

    Task Insert(HolidayTransaction transaction);

    Task<List<HolidayTransaction>> GetByRequestId(Guid requestId);
    
    Task<List<HolidayTransaction>> GetByEarningIds(
        List<Guid> earningIds,
        DateOnly date);
}
