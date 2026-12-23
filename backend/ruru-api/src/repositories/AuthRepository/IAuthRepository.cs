using ruru_api.DTOs.Auth;
using ruru_api.common;
using ruru_api.model;

namespace ruru_api.repositories.AuthRepository;

public interface IAuthRepository
{
    public Task<Result<User>> CreateUser(RegisterUserRequestBody requestBody);
    public Task<Result<User?>> SignIn(SignInRequestBody requestBody);
    public Task<User?> GetUser(string username);
    public Task<string> CreatePasswordResetToken(User user);

    /// <summary>Sets a new password. Also ends every session, because it changes the user's security stamp.</summary>
    public Task<Result<User>> ResetPassword(User user, string token, string newPassword);

    /// <summary>Deletes the account and, through the database's cascade rules, everything saved with it.</summary>
    public Task<Result<User>> DeleteUser(Guid userId, string password);
}