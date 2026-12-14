using Infra;
using Infra.Entities;
using Infra.Entities.HolidayTracking;
using Infra.Entities.HolidayTracking.Accounts;
using Infra.Entities.HolidayTracking.Earnings;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Entities.HolidayTracking.WorkSchedule;
using Infra.Entities.Users;
using LinqToDB;
using Service.Security;

namespace API;

public class MySeeder(MyDatabaseConnection dc, IPasswordHasher hasher)
{

    private void InitializeDatabase()
    {
        dc.CreateTable<User>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<HolidayAccount>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<HolidayEarning>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<HolidayTransaction>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<HolidayRequest>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<WorkSchedule>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<WorkScheduleHistory>(tableOptions: TableOptions.CreateIfNotExists);

        dc.CreateTable<CalendarDay>(tableOptions: TableOptions.CreateIfNotExists);
        
        dc.CreateTable<HolidayTransferRequest>(tableOptions: TableOptions.CreateIfNotExists);
    }
    public void Seed()
    {
        InitializeDatabase();

        // Insert users if the table is empty
        if (!dc.Users.Any())
        {
            for (int i = 1; i <= 10; i++)
            {
                dc.Insert(new User
                {
                    UserId = i.ToString(),
                    Username = $"User{i}",
                    PasswordHash = hasher.HashAndSaltPassword($"User{i}"),
                    Role = UserRole.Admin,
                    IsActive = true
                });
            }
        }

        // Fetch all users once
        var users = dc.Users.ToList();

        // Fetch all holiday accounts once
        var existingAccounts = dc.HolidayAccounts.ToList();

        // Find and insert missing holiday accounts
        foreach (var user in users)
        {
            if (!existingAccounts.Any(a =>
                    a.UserId == user.UserId &&
                    a.Type == HolidayType.Week1_5))
            {
                dc.Insert(new HolidayAccount
                {
                    Id = Guid.NewGuid(),
                    UserId = user.UserId,
                    Type = HolidayType.Week1_5
                });
            }

            if (!existingAccounts.Any(a =>
                    a.UserId == user.UserId &&
                    a.Type == HolidayType.Week6))
            {
                dc.Insert(new HolidayAccount
                {
                    Id = Guid.NewGuid(),
                    UserId = user.UserId,
                    Type = HolidayType.Week6
                });
            }
        }

        // Insert work schedule history if the table is empty
        if (!dc.WorkScheduleHistories.Any())
        {
            foreach (var user in users)
            {
                dc.Insert(new WorkScheduleHistory
                {
                    Id = Guid.NewGuid(),
                    EffectiveFrom = new DateOnly(2026, 09, 05),
                    UserId = user.UserId,
                    MondayHours = 7.5m,
                    TuesdayHours = 7.5m,
                    WednesdayHours = 7.5m,
                    ThursdayHours = 7.5m,
                    FridayHours = 7
                });
            }
        }
    }

    public void SeedForTests()
    {
        InitializeDatabase();

        const string username = "playwright_admin";
        const string password = "PlaywrightPassword123";

        var user = dc.Users.FirstOrDefault(u => u.Username == username);

        if (user == null)
        {
            user = new User
            {
                UserId = Guid.NewGuid().ToString(),
                Username = username,
                PasswordHash = hasher.HashAndSaltPassword(password),
                Role = UserRole.Admin,
                IsActive = true
            };

            dc.Insert(user);
        }

        EnsureHolidayAccounts(user.UserId);
    }
    
    private void EnsureHolidayAccounts(string userId)
    {
        var existingAccounts = dc.HolidayAccounts
            .Where(a => a.UserId == userId)
            .ToList();

        if (!existingAccounts.Any(a => a.Type == HolidayType.Week1_5))
        {
            dc.Insert(new HolidayAccount
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Type = HolidayType.Week1_5
            });
        }

        if (!existingAccounts.Any(a => a.Type == HolidayType.Week6))
        {
            dc.Insert(new HolidayAccount
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Type = HolidayType.Week6
            });
        }
    }
    
}