namespace Service.DTOs.HolidayDTOs;

public record ExpiringHolidayDto(
    DateOnly ExpiryDate,
    DateOnly SelectionDeadline,
    decimal RemainingDays,
    decimal RemainingHours
);