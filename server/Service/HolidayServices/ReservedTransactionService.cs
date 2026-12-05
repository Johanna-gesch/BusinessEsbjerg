using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;

namespace Service.HolidayServices;

public class ReservedTransactionService(
    IRequestRepo requestRepo,
    ITransactionRepo transactionRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ConvertStartedReservationsAsync(DateOnly date)
    {
        var requests = await requestRepo.GetApprovedRequestsStartingOnOrBefore(date);

        if (!requests.Any())
            return;

        // Retrieve all transactions for these requests in one query.
        var requestIds = requests
            .Select(r => r.Id)
            .ToList();

        var transactions = await transactionRepo.GetByRequestIds(requestIds);

        // Only continue if there are negative Reserved transactions to convert.
        var hasReservations = transactions.Any(t =>
            t.TransactionType == HolidayTransactionType.Reserved &&
            t.AmountHours < 0);

        if (!hasReservations)
            return;

        await unitOfWork.BeginTransactionAsync();

        try
        {
            // Group requests by their actual holiday start date
            var requestGroups = requests.GroupBy(r => r.StartDate);

            foreach (var group in requestGroups)
            {
                var groupRequestIds = group
                    .Select(r => r.Id)
                    .ToList();

                await transactionRepo.UpdateReservedTransactionsForRequests(
                    groupRequestIds,
                    group.Key);
            }

            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }
}