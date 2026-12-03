namespace Service.DTOs.HolidayDTOs;

public class UpcomingReservationDto
{
    public Guid RequestId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal ReservedHours { get; set; }
}