using LinqToDB.Mapping;

namespace Infra.Entities.HolidayTracking.Requests;

public class HolidayTransferRequest
{
    [PrimaryKey] public Guid Id { get; set; }
    [Column] public string UserId { get; set; } = "";
    [Column] public Guid HolidayAccountId { get; set; }

    [Column] public int Days { get; set; }
    [Column] public decimal Hours { get; set; }

    [Column] public DateOnly FromExpiryDate { get; set; }

    [Column] public HolidayRequestStatus Status { get; set; }
    [Column] public DateTime CreatedAt { get; set; }
    [Column] public DateTime? DecidedAt { get; set; }
    [Column] public string? RejectionReason { get; set; }
}