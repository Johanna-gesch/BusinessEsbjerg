using Infra;
using Infra.Entities.HolidayTracking.Requests;
using Infra.Entities.HolidayTracking.Transactions;
using Infra.Repositories.Interfaces;

namespace Service.HolidayServices;

/**
 * This class converts reserved transactions to used transactions.
 * It updates transactions instead of duplicating.
 * The transaction date reflects the actual holiday start date.
 */
public class ReservedTransactionService(
    IRequestRepo requestRepo,
    ITransactionRepo transactionRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ConvertStartedReservationsAsync(DateOnly date)
    {
        var requests =
            await requestRepo.GetApprovedRequestsStartingOnOrBefore(date);

        var reservationsToUpdate = new List<HolidayTransaction>();

        foreach (var request in requests)
        {
            var transactions =
                await transactionRepo.GetByRequestId(request.Id);

            var reservations = transactions.Where(t =>
                    t.TransactionType == HolidayTransactionType.Reserved &&
                    t.AmountHours < 0)
                .ToList();

            foreach (var transaction in reservations)
            {
                transaction.TransactionType = HolidayTransactionType.Used;
                transaction.TransactionDate = request.StartDate;

                reservationsToUpdate.Add(transaction);
            }
        }

        if (!reservationsToUpdate.Any())
            return;

        await unitOfWork.BeginTransactionAsync();

        try
        {
            foreach (var transaction in reservationsToUpdate)
                await transactionRepo.Update(transaction);

            await unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }
}