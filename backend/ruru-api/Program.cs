using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Amazon.SimpleEmailV2;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using ruru_api.common;
using ruru_api.controller;
using ruru_api.DTOs.Auth;
using ruru_api.services.AuthService;
using ruru_api.services.OnboardingService;
using ruru_api.services.ExerciseService;
using ruru_api.services.TrainingPlanService;
using ruru_api.repositories.TrainingPlanRepository;
using ruru_api.ai;
using ruru_api.email;
using ruru_api.repositories.ExerciseRepository;
using ruru_api.repositories.ProfileRepository;
using ruru_api.services.WorkoutService;
using ruru_api.data;
using ruru_api.model;
using ruru_api.repositories;
using ruru_api.repositories.AuthRepository;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    // Enums (onboarding answers) are sent and received as names, e.g. "BuildMuscle".
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));


builder.Services.AddDbContext<RuruDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddIdentity<User, IdentityRole<Guid>>(options =>
{
    // Off until there's a confirmation email: with it on, nobody could log back in after logging out.
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequiredLength = 8;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireDigit = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    
    options.User.RequireUniqueEmail = true;
}).AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<RuruDbContext>()
    .AddDefaultTokenProviders();

// How long a password reset link works; the email says so too (AuthService).
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));

// Registered after AddIdentity: AddIdentity makes its cookie scheme the default,
// so these options switch the API back to bearer tokens.
// Tokens are issued by AuthService with the same key, issuer and audience.
var jwtSettings = builder.Configuration.GetSection("Api");
var jwtIssuer = jwtSettings["Authority"];
var jwtAudience = jwtSettings["Audience"];
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"] ?? string.Empty)),
            ValidateIssuer = !string.IsNullOrEmpty(jwtIssuer),
            ValidIssuer = jwtIssuer,
            ValidateAudience = !string.IsNullOrEmpty(jwtAudience),
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
        };
        options.Events = new JwtBearerEvents { OnTokenValidated = SessionCheck.ValidateAsync };
    });
builder.Services.AddAuthorization();


builder.Services.AddCors(option =>
{
    option.AddPolicy("OpenPolicy", policy =>
    {
        policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
    });
});

builder.Services.AddScoped<IWorkoutRepository, WorkoutRepository>();
builder.Services.AddScoped<IWorkoutService, WorkoutService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProfileRepository, ProfileRepository>();
builder.Services.AddScoped<IOnboardingService, OnboardingService>();
builder.Services.AddScoped<IExerciseRepository, ExerciseRepository>();
builder.Services.AddScoped<IExerciseService, ExerciseService>();
builder.Services.AddScoped<ITrainingPlanRepository, TrainingPlanRepository>();
builder.Services.AddScoped<ITrainingPlanService, TrainingPlanService>();

// Email goes through Amazon SES when it's set up; otherwise it's logged (see LogEmailSender).
if (string.IsNullOrEmpty(builder.Configuration["Email:From"]))
{
    builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
}
else
{
    builder.Services.AddSingleton<IAmazonSimpleEmailServiceV2, AmazonSimpleEmailServiceV2Client>();
    builder.Services.AddSingleton<IEmailSender, SesEmailSender>();
}

// AI training plans: Claude through Anthropic's Messages API. Needs Anthropic:ApiKey in user secrets.
builder.Services.AddHttpClient<IPlanGenerator, AnthropicPlanGenerator>(client =>
{
    client.BaseAddress = new Uri("https://api.anthropic.com/");
    client.Timeout = TimeSpan.FromMinutes(3);
});

// Password reset links are signed with these keys. Kept on disk in production so a deploy doesn't break sent links.
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// Slows down password guessing and email flooding: a limit per IP address on everything under /api/Auth.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsJsonAsync(new ErrorResponse("Too many tries. Wait a minute and try again."), cancellationToken);
    options.AddPolicy(AuthController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue("Api:AuthRequestsPerMinute", 20),
            Window = TimeSpan.FromMinutes(1),
        }));
});

// Unhandled exceptions become an ErrorResponse with a matching status code (see GlobalExceptionHandler).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();


var app = builder.Build();

// `--migrate` updates the database and exits. The deploy runs it before starting the new version.
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<RuruDbContext>().Database.MigrateAsync();
    return;
}

// First in the pipeline so it catches exceptions from everything after it.
app.UseExceptionHandler();

// Make sure every role in the UserRole enum exists in the database (safe to run on every startup)
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    foreach (var roleName in Enum.GetNames<UserRole>())
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }
    }
}

// Add any starter exercises that aren't in the database yet (safe to run on every startup).
using (var scope = app.Services.CreateScope())
{
    var exerciseService = scope.ServiceProvider.GetRequiredService<IExerciseService>();
    try
    {
        var seeded = await exerciseService.SeedAsync();
        if (seeded.Value > 0)
        {
            app.Logger.LogInformation("Added {Count} starter exercises.", seeded.Value);
        }
    }
    catch (Exception exception)
    {
        // Don't stop the API from starting; the usual cause is a migration that hasn't been applied.
        app.Logger.LogError(exception, "Couldn't seed the starter exercises. Run 'dotnet ef database update' and restart.");
    }
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ruru-api v1");
    });
}

app.UseHttpsRedirection();

app.UseCors("OpenPolicy");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// For the deploy: 200 once the API is up and can reach the database.
app.MapGet("/api/health", async (RuruDbContext database, CancellationToken cancellationToken) =>
    await database.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok()
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable));

app.Run();

// Lets the API tests start this app in memory (WebApplicationFactory<Program>).
public partial class Program { }
