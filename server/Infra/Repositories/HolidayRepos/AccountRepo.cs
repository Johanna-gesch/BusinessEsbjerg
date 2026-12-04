using Infra.Entities.HolidayTracking.Accounts;
using Infra.Repositories.Interfaces;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Infra.Repositories.HolidayRepos;


/**
 * Get and create accounts
 */
public class AccountRepo(MyDatabaseConnection dc) : IAccountRepo
{
    public async Task InsertAsync(HolidayAccount account)
    {
        await dc.InsertAsync(account);
    }

    public async Task<HolidayAccount?> GetByIdAsync(Guid id)
    {
        return await dc.HolidayAccounts.FirstOrDefaultAsync(ha => ha.Id == id);
    }

    public async Task<ICollection<HolidayAccount>> GetUserAccountsAsync(string userId)
    {
        return await dc.HolidayAccounts
            .Where(ha => ha.UserId == userId)
            .ToListAsync();
    }
    
    public async Task<List<HolidayAccount>> GetAllAsync()
    {
        return await dc.HolidayAccounts.ToListAsync();
    }
    
    public async Task InsertManyAsync(IEnumerable<HolidayAccount> accounts)
    {
        await dc.BulkCopyAsync(accounts);
    }
}