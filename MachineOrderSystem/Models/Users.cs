namespace MachineOrderSystem.Shared.Models;

using Microsoft.EntityFrameworkCore;
public class User
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum UserRole
{
    Admin = 0,
    Economist = 1,
    Operator = 2
}