using Infra.Entities.HolidayTracking.Transactions;

namespace Infra.Repositories.Interfaces;

public interface ITransactionRepo
{
    Task<List<HolidayTransaction>> GetByAccount(Guid accountId);

    Task Insert(HolidayTransaction transaction);

    Task<List<HolidayTransaction>> GetByRequestId(Guid requestId);

    Task Update(HolidayTransaction transaction);
}
