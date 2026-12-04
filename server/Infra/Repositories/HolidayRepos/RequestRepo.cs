using Infra.Entities.HolidayTracking.Requests;
using Infra.Repositories.Interfaces;
using LinqToDB;
using LinqToDB.Async;

namespace Infra.Repositories.HolidayRepos;


/**
 * Get and set requests. 
 */
public class RequestRepo(MyDatabaseConnection dc) : IRequestRepo
{
    public async Task Insert(HolidayRequest request)
    {
        await dc.InsertAsync(request);
    }

    public async Task<HolidayRequest?> GetById(Guid id)
    {
        return await dc.HolidayRequests.FirstOrDefaultAsync(hr => hr.Id == id);
    }

    public async Task Update(HolidayRequest request)
    {
        await dc.UpdateAsync(request);
    }

    public async Task<List<HolidayRequest>> GetAll()
    {
        return await dc.HolidayRequests
            .ToListAsync();
    }

    public async Task<List<HolidayRequest>> GetByUserId(string id)
    {
        return await dc.HolidayRequests
            .Where(hr => hr.UserId == id)
            .ToListAsync();
    }

    public async Task<List<HolidayRequest>> GetApprovedRequestsStartingOnOrBefore(DateOnly date)
    {
        return await dc.GetTable<HolidayRequest>()
            .Where(r =>
                r.Status == HolidayRequestStatus.Approved &&
                r.StartDate <= date)
            .ToListAsync();    
    }
    
    public async Task<bool> HasOverlappingRequest(
        string userId,
        DateOnly startDate,
        DateOnly endDate)
    {
        return await dc.HolidayRequests.AnyAsync(r =>
            r.UserId == userId &&
            r.Status != HolidayRequestStatus.Rejected &&
            r.Status != HolidayRequestStatus.Cancelled &&
            startDate <= r.EndDate &&
            endDate >= r.StartDate);
    }
}