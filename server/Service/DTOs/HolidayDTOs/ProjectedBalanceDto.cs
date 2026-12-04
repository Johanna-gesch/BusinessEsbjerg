namespace Service.DTOs.HolidayDTOs;

public class ProjectedBalanceDto
{
    public decimal BalanceHours { get; set; }
    public List<UpcomingReservationDto> UpcomingReservations { get; set; } = [];
}