using Infra;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.WorkSchedule;
using Infra.Repositories.Interfaces;
using Service.DTOs.SharedCalendarDTos;

namespace Service.HolidayServices;

/*
 * Builds the shared calendar. For every employee with a work schedule it tells,
 * for each day in a period, it tells the status of the employee.
 */

public class SharedCalendarService(
    ISharedCalendarRepo repo,
    IUserRepo userRepo,
    IWorkScheduleRepo workScheduleRepo, 
    CalendarDayService calendarDayService)
{
    private const int MaxPeriodInDays = 366;
    
    // For every employee, tells for each day in the period whether the
    // employee is at work, on holiday or off.

    
    public async Task<List<SharedCalendarEmployeeDto>> GetCalendar(
        DateOnly start,
        DateOnly end)
    {
        if (end < start)
            throw new ValidationException("End date must be on or after start date");

        if (end.DayNumber - start.DayNumber > MaxPeriodInDays)
            throw new ValidationException(
                $"The period cannot be longer than {MaxPeriodInDays} days");

        // Fetch all required data once
        var users = await userRepo.GetAll();
        var schedules = await workScheduleRepo.GetAllHistoryUpTo(end);
        var publicHolidays = await calendarDayService.GetHolidayDates(start, end);
        var approvedRequests = await repo.GetOverlapping(
            start, end, HolidayRequestStatus.Approved);

        // Group schedules by user and sort them once
        var schedulesByUser = schedules
            .GroupBy(s => s.UserId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(s => s.EffectiveFrom)
                    .ToList());

        // Build a set of holiday dates for each user
        var holidayDatesByUser = new Dictionary<string, HashSet<DateOnly>>();

        foreach (var request in approvedRequests)
        {
            if (!holidayDatesByUser.TryGetValue(request.UserId, out var dates))
            {
                dates = [];
                holidayDatesByUser[request.UserId] = dates;
            }

            var firstDate = request.StartDate < start
                ? start
                : request.StartDate;

            var lastDate = request.EndDate > end
                ? end
                : request.EndDate;

            for (var date = firstDate; date <= lastDate; date = date.AddDays(1))
            {
                dates.Add(date);
            }
        }

        var result = new List<SharedCalendarEmployeeDto>();

        foreach (var user in users.OrderBy(u => u.Username))
        {
            if (!schedulesByUser.TryGetValue(user.UserId, out var userSchedules))
                continue;

            holidayDatesByUser.TryGetValue(user.UserId, out var userHolidayDates);
            userHolidayDates ??= [];

            var days = new List<SharedCalendarDayDto>();

            for (var date = start; date <= end; date = date.AddDays(1))
            {
                days.Add(new SharedCalendarDayDto
                {
                    Date = date,
                    Status = GetStatus(
                        date,
                        userSchedules,
                        publicHolidays,
                        userHolidayDates)
                });
            }

            result.Add(new SharedCalendarEmployeeDto
            {
                UserId = user.UserId,
                Username = user.Username,
                Days = days
            });
        }

        return result;
    }


    
    /*
     * Decides the status of one day for one employee. The order of the checks matters:
     * Public holiday first, then days the employee does not 
     */
    
    private static SharedCalendarDayStatus GetStatus(
        DateOnly date,
        List<WorkScheduleHistory> schedulesNewestFirst,
        HashSet<DateOnly> publicHolidays,
        HashSet<DateOnly> approvedHolidayDates)
    {
        // Public holidays always have first priority
        if (publicHolidays.Contains(date))
            return SharedCalendarDayStatus.PublicHoliday;

        // Find the newest schedule that had started on this date
        var low = 0;
        var high = schedulesNewestFirst.Count;

        while (low < high)
        {
            var mid = low + (high - low) / 2;

            if (schedulesNewestFirst[mid].EffectiveFrom <= date)
                high = mid;
            else
                low = mid + 1;
        }

        var schedule = low < schedulesNewestFirst.Count
            ? schedulesNewestFirst[low]
            : null;

        if (schedule is null || HoursFor(schedule, date.DayOfWeek) == 0)
            return SharedCalendarDayStatus.Off;

        return approvedHolidayDates.Contains(date)
            ? SharedCalendarDayStatus.Holiday
            : SharedCalendarDayStatus.Working;
    }


    private static decimal HoursFor(WorkScheduleHistory schedule, DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => schedule.MondayHours,
        DayOfWeek.Tuesday => schedule.TuesdayHours,
        DayOfWeek.Wednesday => schedule.WednesdayHours,
        DayOfWeek.Thursday => schedule.ThursdayHours,
        DayOfWeek.Friday => schedule.FridayHours,
        _ => 0m
    };
}