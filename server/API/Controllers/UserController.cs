using Infra.Entities;
using Infra.Entities.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Service;
using Service.DTOs.LoginDTOs;
using Service.DTOs.UserDTOs;

namespace API.Controllers;

[ApiController]
public class UserController(UserService service, IAuthenticationService authenticationService) : ControllerBase
{
    [Authorize(Roles = "Admin")]
    [HttpPost(nameof(CreateUser))]
    public async Task CreateUser([FromBody] CreateUserDto dto)
    {
        await service.Insert(dto);
    }
    
    [HttpGet(nameof(GetUsers))]
    public async Task<List<UserResponseDto>> GetUsers()
    {
        var users = await service.GetAll();
        
        return users.Select(user => new UserResponseDto
        {
            UserId = user.UserId,
            Username = user.Username,
            Role = user.Role,
            IsActive = user.IsActive
        }).ToList();
    }

    [HttpGet(nameof(GetUserById))]
    public async Task<UserResponseDto> GetUserById(string id)
    {
        var user = await service.GetById(id);
        
        return new UserResponseDto
        {
            UserId = user.UserId,
            Username = user.Username,
            Role = user.Role,
            IsActive = user.IsActive
        };
    }

    [Authorize(Roles = "Admin")]
    [HttpPut(nameof(UpdateUser))]
    public async Task UpdateUser([FromBody]UpdateUserDto dto)
    {
        await service.Update(dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete(nameof(DeleteUser))]
    public async Task DeleteUser(string userId)
    {
        await service.Delete(userId);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDTO>> Login([FromBody]
        LoginRequestDTO request)
    {
        string? token = await authenticationService.Login(
            request.Username,
            request.Password);

        if (token == null)
        {
            return Unauthorized();
        }

        return Ok(new LoginResponseDTO
        {
            Token = token
        });
    }
}