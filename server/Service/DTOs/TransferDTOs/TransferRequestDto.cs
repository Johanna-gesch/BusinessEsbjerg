using Infra.Entities.HolidayTracking.Requests;

namespace Service.DTOs.TransferDTOs;

public class TransferRequestDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public int Days { get; set; }
    public decimal Hours { get; set; }
    public DateOnly FromExpiryDate { get; set; }
    public HolidayRequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? RejectionReason { get; set; }
}