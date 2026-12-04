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

        var hasReservations = false;

        foreach (var request in requests)
        {
            var transactions = await transactionRepo.GetByRequestId(request.Id);

            if (transactions.Any(t =>
                    t.TransactionType == HolidayTransactionType.Reserved))
            {
                hasReservations = true;
                break;
            }
        }

        if (!hasReservations)
            return;

        await unitOfWork.BeginTransactionAsync();

        try
        {
            // Group requests by their actual holiday start date
            var requestGroups = requests.GroupBy(r => r.StartDate);

            foreach (var group in requestGroups)
            {
                var requestIds = group
                    .Select(r => r.Id)
                    .ToList();

                await transactionRepo.UpdateReservedTransactionsForRequests(
                    requestIds,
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