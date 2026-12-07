using Infra.Entities;

namespace Service.DTOs.HolidayDTOs;

public record ExpiringHolidayReminderForAccountantDto(
    string UserId,
    string UserName,
    DateOnly ExpiryDate,
    decimal RemainingDays,
    decimal RemainingHours,
    HolidayType AccountType
);