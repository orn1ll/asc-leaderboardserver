using APCServer.Data;
using APCServer.Entities;
using APCServer.DTO;
using Microsoft.EntityFrameworkCore;

namespace APCServer.Services;

public enum LoginResult : int
{
    Success = 0,
    IncorrectPassword = 1,
    UnknownUser = 2,
    UserExists = 3
}

public interface ILoginService
{
    public Task<(LoginResult res, string permissions)> CheckLoginAsync(string userEmail, string password);
    public Task<LoginResult> RegisterAsync(string userEmail, string password);
    public Task<LoginResult> SetUserParams(string userEmail, string role);
    public Task<List<UserAdminDTO>> GetAllUsers();
}

public class LoginService : ILoginService
{
    private readonly ApcDbContext _context;
    private readonly IHashService _hashService;

    public LoginService(ApcDbContext context, IHashService hashService)
    {
        _context = context;
        _hashService = hashService;
    }


    public async Task<(LoginResult res, string permissions)> CheckLoginAsync(string userEmail, string password)
    {
        User? user = await _context.UserAuth.FirstOrDefaultAsync(x => x.UserEmail == userEmail);

        if(user is null)
            return (LoginResult.UnknownUser, String.Empty);

        bool res = await _hashService.CompareAsync(password, user.PasswordHash);

        return res ? (LoginResult.Success, user.Role)  : (LoginResult.IncorrectPassword, String.Empty);
    }


    public async Task<LoginResult> RegisterAsync(string userEmail, string password)
    {
        if(await _context.UserAuth.AnyAsync(x => x.UserEmail == userEmail))
            return LoginResult.UserExists;
        
        string passwordHash = await _hashService.HashAsync(password);
        
        await _context.UserAuth.AddAsync(new User
        {
            UserEmail = userEmail,
            PasswordHash = passwordHash,
            Role = "UNSPECIFIED"
        });

        await _context.SaveChangesAsync();
        return LoginResult.Success;
    }

    public async Task<List<UserAdminDTO>> GetAllUsers()
    {
        return await _context.UserAuth.OrderByDescending(x => x.CreatedAt)
                                        .Select(x => new UserAdminDTO(x.UserEmail, x.Role, x.CreatedAt))
                                        .ToListAsync();
    }

    public async Task<LoginResult> SetUserParams(string userEmail, string role)
    {
        //Add role validation later, kinda lazy atm
        User? user = await _context.UserAuth.FirstOrDefaultAsync(x => x.UserEmail == userEmail);

        if(user is null)
            return LoginResult.UnknownUser;

        user.Role = role;
        await _context.SaveChangesAsync();

        return LoginResult.Success;
    }
}