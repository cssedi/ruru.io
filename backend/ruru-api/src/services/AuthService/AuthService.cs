using Microsoft.AspNetCore.Identity;
using ruru_api.DTOs.Auth;
using ruru_api.common;
using ruru_api.email;
using ruru_api.model;
using ruru_api.repositories.AuthRepository;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ruru_api.services.AuthService;

public class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepository;
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly IConfiguration _configuration;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IAuthRepository authRepository, UserManager<User> userManager, SignInManager<User> signInManager,IConfiguration configuration, RoleManager<IdentityRole<Guid>> roleManager, IEmailSender emailSender, ILogger<AuthService> logger)
    {
        _authRepository = authRepository;
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _roleManager = roleManager;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task<Result<UserSignInResponseBody>> CreateUserAsync(RegisterUserRequestBody requestBody)
    {
        if (requestBody.Password != requestBody.ConfirmPassword)
        {
            return Result<UserSignInResponseBody>.Failure("Passwords do not match.");
        }

        if (requestBody.DateOfBirth is not { } dateOfBirth)
        {
            return Result<UserSignInResponseBody>.Failure("Enter your date of birth.");
        }

        if (Age.Problem(dateOfBirth) is { } problem)
        {
            return Result<UserSignInResponseBody>.Failure(problem);
        }

        var result = await _authRepository.CreateUser(requestBody);
        if (!result.Succeeded)
        {
            return Result<UserSignInResponseBody>.Failure(result.Errors);
        }

        return Result<UserSignInResponseBody>.Success(new UserSignInResponseBody
        {
            Message = "Registration Successful!",
            Token = await GenerateJwtToken(result.Value!)
        });
    }

    public async Task<Result<UserSignInResponseBody>> SignInAsync(SignInRequestBody requestBody)
    {
        var signInResult = await _authRepository.SignIn(requestBody);
        
        if (!signInResult.Succeeded)
        {
            return Result<UserSignInResponseBody>.Failure(signInResult.Errors);
        }
        
        User? user = await _userManager.FindByEmailAsync(requestBody.Email);

        return Result<UserSignInResponseBody>.Success(new UserSignInResponseBody
        {
            Message = "Sign in Successful!",
            Token = await GenerateJwtToken(user)
        });

    }

    public async Task<Result<MessageResponse>> ForgotPasswordAsync(ForgotPasswordRequestBody requestBody)
    {
        var user = await _authRepository.GetUser(requestBody.Email);
        if (user is not null)
        {
            var token = await _authRepository.CreatePasswordResetToken(user);
            var link = $"{_configuration["App:WebUrl"]?.TrimEnd('/')}/#/reset?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
            try
            {
                await _emailSender.SendAsync(user.Email!, "Reset your ruru password",
                    $"Hi {user.FirstName},\n\nOpen this link to choose a new password. It works once, for one hour:\n\n{link}\n\n" +
                    "If you didn't ask for this, you can ignore this email. Your password hasn't changed.");
            }
            catch (Exception exception)
            {
                // Failing here would tell the caller that the account exists.
                _logger.LogError(exception, "Couldn't send a password reset email.");
            }
        }

        return Result<MessageResponse>.Success(new MessageResponse
        {
            Message = "If there's an account for that email, we've sent a link to reset the password."
        });
    }

    public async Task<Result<MessageResponse>> ResetPasswordAsync(ResetPasswordRequestBody requestBody)
    {
        if (requestBody.Password != requestBody.ConfirmPassword)
        {
            return Result<MessageResponse>.Failure("Passwords do not match.");
        }

        var user = await _authRepository.GetUser(requestBody.Email);
        if (user is null)
        {
            return Result<MessageResponse>.Failure(AuthRepository.ExpiredLink);
        }

        var result = await _authRepository.ResetPassword(user, requestBody.Token, requestBody.Password);
        return result.Succeeded
            ? Result<MessageResponse>.Success(new MessageResponse { Message = "Your password has been changed. Log in with the new one." })
            : Result<MessageResponse>.Failure(result.Errors);
    }

    public async Task<Result<MessageResponse>> DeleteAccountAsync(Guid userId, DeleteAccountRequestBody requestBody)
    {
        var result = await _authRepository.DeleteUser(userId, requestBody.Password);
        return result.Succeeded
            ? Result<MessageResponse>.Success(new MessageResponse { Message = "Your account has been deleted." })
            : Result<MessageResponse>.Failure(result.Errors);
    }

    private async Task<string> GenerateJwtToken(User? user)
    {
        if (user == null)
        {
            return "";
        }
        var jwtSettings = _configuration.GetSection("Api");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), // unique token ID
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(SessionCheck.StampClaim, user.SecurityStamp ?? string.Empty),
            new Claim("FullName", (user.FirstName + user.LastName) ?? string.Empty)
        };
        // Add all user roles as claims
        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));
        var token = new JwtSecurityToken(
            issuer: jwtSettings["Authority"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpireMinutes"]!)),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    
    
    
}