namespace APCServer.DTO;

public class UserAdminDTO
{
    public string UserEmail { get; set; } = String.Empty;
    public string Role { get; set; } = String.Empty;
    public DateTime JoinedAt { get; set; }

    public UserAdminDTO(string userEmail, string role, DateTime joinedAt)
    {
        UserEmail = userEmail;
        Role = role;
        JoinedAt = joinedAt;
    }
}