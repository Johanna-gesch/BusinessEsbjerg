using Infra.Repositories.Interfaces;

namespace Service.HolidayServices;

public class ReservedTransactionService(
    IRequestRepo requestRepo,
    ITransactionRepo transactionRepo,
    IUnitOfWork unitOfWork)
{
    public async Task ConvertStartedReservationsAsync(DateOnly date)
    {
        var requests =
            await requestRepo.GetApprovedRequestsStartingOnOrBefore(date);

        if (!requests.Any())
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