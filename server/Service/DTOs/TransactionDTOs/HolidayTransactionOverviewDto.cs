using Infra.Entities;
using Infra.Entities.HolidayTracking.Transactions;

namespace Service.DTOs.TransactionDTOs;

/**
 * This DTO represents the simplified transaction history shown to an employee.
 * Multiple Used transactions belonging to the same holiday request are grouped
 * into one entry.
 */
public class HolidayTransactionOverviewDto
{
    public Guid Id { get; set; }
    public DateOnly TransactionDate { get; set; }
    public DateOnly CreatedAt { get; set; }
    public HolidayTransactionType TransactionType { get; set; }
    public string? Description { get; set; }
    public decimal AmountHours { get; set; }
    public HolidayType? AccountType { get; set; }
}