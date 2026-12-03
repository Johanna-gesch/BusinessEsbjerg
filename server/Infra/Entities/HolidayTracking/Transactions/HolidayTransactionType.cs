namespace Infra.Entities.HolidayTracking.Transactions;

public enum HolidayTransactionType
{
    Earned,
    Used,
    TransferredIn,
    TransferredOut,
    PaidOut,
    Adjustment,
    Reserved
}