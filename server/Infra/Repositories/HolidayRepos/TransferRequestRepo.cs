using Infra.Entities.HolidayTracking.Requests;
using Infra.Repositories.Interfaces;
using LinqToDB;
using LinqToDB.Async;

namespace Infra.Repositories.HolidayRepos;

public class TransferRequestRepo (MyDatabaseConnection dc) : ITransferRequestRepo
{
    public async Task Insert(HolidayTransferRequest request)
    {
        await dc.InsertAsync(request);
    }

    public async Task Update(HolidayTransferRequest request)
    {
        await dc.UpdateAsync(request);
    }

    public async Task<HolidayTransferRequest?> GetById(Guid id)
    {
        return await dc.HolidayTransferRequests
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<HolidayTransferRequest>> GetByUserId(string userId)
    {
        return await dc.HolidayTransferRequests
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<HolidayTransferRequest>> GetAll()
    {
        return await dc.HolidayTransferRequests
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
    }
    
    public async Task<bool> HasActiveRequestForExpiry(
        string userId,
        DateOnly expiryDate)
    {
        return await dc.HolidayTransferRequests.AnyAsync(r =>
            r.UserId == userId &&
            r.FromExpiryDate == expiryDate &&
            (r.Status == HolidayRequestStatus.Pending ||
             r.Status == HolidayRequestStatus.Approved));
    }
}