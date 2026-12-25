namespace APCServer.DTO;

public class UserAdminDTO
{
    public string UserEmail { get; set; } = String.Empty;
    public string Role { get; set; } = String.Empty;
    public DateTime JoinedAt { get; set; }

    public UserAdminDTO(string email, string role, DateTime joinedAt)
    {
        UserEmail = email;
        Role = role;
        JoinedAt = joinedAt;
    }
}