using Microsoft.AspNetCore.Identity;
using ruru_api.DTOs.Auth;
using ruru_api.services.AuthService;
using ruru_api.common;
using ruru_api.data;
using ruru_api.model;

namespace ruru_api.repositories.AuthRepository;

public class AuthRepository : IAuthRepository
{
    public const string ExpiredLink = "This link has expired or was already used. Ask for a new one.";

    private readonly RuruDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;

    public AuthRepository(RuruDbContext context, UserManager<User> userManager, SignInManager<User> signInManager, RoleManager<IdentityRole<Guid>> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
    }

    public async Task<Result<User>> CreateUser(RegisterUserRequestBody requestBody)
    {
        var roleName = nameof(UserRole.User);

        // Check before creating the user: AddToRoleAsync throws (rather than failing) if the role is missing
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            return Result<User>.Failure($"Role '{roleName}' does not exist.");
        }

        var user = new User
        {
            UserName = requestBody.Email, // Identity requires a UserName
            Email = requestBody.Email,
            FirstName = requestBody.FirstName,
            LastName = requestBody.LastName,
            // Saved with the user, so onboarding already knows it.
            Profile = new UserProfile { DateOfBirth = requestBody.DateOfBirth, UpdatedAt = DateTime.UtcNow },
        };

        // Fails with the password / unique-email rules configured in Program.cs
        var createResult = await _userManager.CreateAsync(user, requestBody.Password);
        if (!createResult.Succeeded)
        {
            return Result<User>.Failure(createResult.Errors.Select(e => e.Description));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, roleName);
        if (!roleResult.Succeeded)
        {
            // Don't leave a user in the database without a role
            await _userManager.DeleteAsync(user);
            return Result<User>.Failure(roleResult.Errors.Select(e => e.Description));
        }

        return Result<User>.Success(user);
    }

    public async Task<Result<User?>> SignIn(SignInRequestBody requestBody)
    {
        var userResult = await _userManager.FindByEmailAsync(requestBody.Email);
        
        if (userResult  == null)
        {
            return Result<User?>.Failure("The email address is not registered on our system. Would you like to create an account?");
        }
        
        var signInResult = await _signInManager.CheckPasswordSignInAsync(userResult, requestBody.Password, lockoutOnFailure: true);
        if (signInResult.RequiresTwoFactor)
        {
            return Result<User?>.Failure("Please verify your account to continue.");
        }
        if (signInResult.IsLockedOut)
        {
            return Result<User?>.Failure("Too many wrong passwords. Try again in a few minutes.");
        }

        if (signInResult.IsNotAllowed)
        {
            return Result<User?>.Failure("Your account is not allowed to sign in.");
        }

        // A wrong password is none of the cases above, so it has to be checked on its own.
        if (!signInResult.Succeeded)
        {
            return Result<User?>.Failure("Email or password is incorrect.");
        }

        return Result<User?>.Success(userResult);
    }

    public async Task<User?> GetUser(string email)
    {
        var response = await _userManager.FindByEmailAsync(email);
        if (response == null)
        {
            return null;
        }
        return response;
    }

    public Task<string> CreatePasswordResetToken(User user) => _userManager.GeneratePasswordResetTokenAsync(user);

    public async Task<Result<User>> ResetPassword(User user, string token, string newPassword)
    {
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
        {
            return Result<User>.Failure(result.Errors.Select(e =>
                e.Code == nameof(IdentityErrorDescriber.InvalidToken) ? ExpiredLink : e.Description));
        }

        // Someone who locked themselves out by guessing can log in with the new password straight away.
        await _userManager.SetLockoutEndDateAsync(user, null);
        return Result<User>.Success(user);
    }

    public async Task<Result<User>> DeleteUser(Guid userId, string password)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result<User>.Failure("This account no longer exists.");
        }

        // Counts towards the same lockout as logging in, so the password can't be guessed here either.
        var check = await _signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            return Result<User>.Failure(check.IsLockedOut
                ? "Too many wrong passwords. Try again in a few minutes."
                : "That password isn't right.");
        }

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded
            ? Result<User>.Success(user)
            : Result<User>.Failure(result.Errors.Select(e => e.Description));
    }
}
