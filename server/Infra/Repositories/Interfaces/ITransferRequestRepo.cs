using Infra.Entities.HolidayTracking.Requests;

namespace Infra.Repositories.Interfaces;

public interface ITransferRequestRepo
{
    Task Insert(HolidayTransferRequest request);
    Task Update(HolidayTransferRequest request);
    Task<HolidayTransferRequest?> GetById(Guid id);
    Task<List<HolidayTransferRequest>> GetByUserId(string userId);
    Task<List<HolidayTransferRequest>> GetAll(); 
    
    Task<bool> HasActiveRequestForExpiry(
        string userId,
        DateOnly expiryDate);
}