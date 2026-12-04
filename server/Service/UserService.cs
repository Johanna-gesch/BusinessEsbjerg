using Infra;
using Infra.Entities.Users;
using Service.DTOs.UserDTOs;
using Infra.Repositories.Interfaces;
using Service.HolidayServices;
using Service.HolidayServices.Accounts;
using Service.Security;

namespace Service;

public class UserService(
    IUserRepo repo ,
    IPasswordHasher hasher,
    AccountService accountService)
{
    public async Task<List<User>> GetAll() {
        return await repo.GetAll();
    }

    public async Task<User> GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ValidationException("User id cannot be null or empty");
        
        return await repo.GetById(id)
            ?? throw new NotFoundException($"User with this id '{id}' not found");
    }

    public async Task Update(UpdateUserDto dto)
    {
        var user = await repo.GetById(dto.UserId)
            ?? throw new ValidationException("User not found");
        
        if (!string.IsNullOrWhiteSpace(dto.Username))
            user.Username = dto.Username;
        
        await repo.Update(user);
    }

    
    public async Task Insert(CreateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            throw new ValidationException("Username and password are required");
        
        var newUser = new User
        {
            UserId = Guid.NewGuid().ToString(),
            Username = dto.Username,
            PasswordHash = hasher.HashAndSaltPassword(dto.Password),
            Role = dto.Role,
        };
        await repo.Insert(newUser);

        await accountService.CreateDefaultAccountsAsync(newUser.UserId);
    }

    public async Task Delete(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ValidationException("User id cannot be null or empty");

        var user = await repo.GetById(userId) ?? throw new NotFoundException($"User with id '{userId}' not found");

        await repo.Delete(user);
    }
}
