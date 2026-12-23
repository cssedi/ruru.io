using ruru_api.DTOs.Auth;
using ruru_api.common;
using ruru_api.model;

namespace ruru_api.services.AuthService;

public interface IAuthService
{
    public Task<Result<UserSignInResponseBody>> CreateUserAsync(RegisterUserRequestBody requestBody);
    public Task<Result<UserSignInResponseBody>> SignInAsync(SignInRequestBody requestBody);

    /// <summary>Emails a reset link if the account exists. The answer is the same either way.</summary>
    public Task<Result<MessageResponse>> ForgotPasswordAsync(ForgotPasswordRequestBody requestBody);
    public Task<Result<MessageResponse>> ResetPasswordAsync(ResetPasswordRequestBody requestBody);
    public Task<Result<MessageResponse>> DeleteAccountAsync(Guid userId, DeleteAccountRequestBody requestBody);
}