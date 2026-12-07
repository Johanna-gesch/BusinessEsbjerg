namespace Service.DTOs.HolidayDTOs;

public class ProjectedBalanceDto
{
    public decimal BalanceHours { get; set; }
    public decimal Week1_5BalanceHours { get; set; }
    public decimal Week6BalanceHours { get; set; }
    public List<UpcomingReservationDto> UpcomingReservations { get; set; } = [];
    public decimal AverageDailyHours { get; set; }
}