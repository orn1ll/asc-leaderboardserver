namespace APCServer.DTO;

public class UserAdminRequestDTO
{
    public string UserEmail { get; set; } = String.Empty;
    public string Role { get; set; } = String.Empty;

    public UserAdminRequestDTO(string email, string role)
    {
        UserEmail = email;
        Role = role;
    }
}