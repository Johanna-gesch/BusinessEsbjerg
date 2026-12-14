using Infra.Entities.Users;

namespace Service.DTOs.UserDTOs;

public class UserResponseDto
{
    public string UserId { get; set; } = "";
    public string Username { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
}