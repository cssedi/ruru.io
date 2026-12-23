namespace ruru_api.DTOs.Auth;

public class ResetPasswordRequestBody
{
    public string Email { get; set; } = null!;

    /// <summary>The token from the emailed link.</summary>
    public string Token { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string ConfirmPassword { get; set; } = null!;
}
