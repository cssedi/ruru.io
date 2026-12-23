using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ruru_api.Tests.Api;

public class AuthApiTests : IClassFixture<RuruApiFactory>
{
    private readonly RuruApiFactory _factory;

    public AuthApiTests(RuruApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_ReturnsTokenAndMessageAtTheTopLevel()
    {
        // The web app reads `token` straight off the body. A `{ "value": { ... } }` wrapper
        // made it show "Email or password is incorrect" after a successful registration.
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(NewEmail()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("value", out _));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("token").GetString()));
        Assert.Equal("Registration Successful!", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Register_WithMismatchedPasswords_ReturnsBadRequestWithMessage()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(NewEmail(), "test123##", "different1##"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Passwords do not match.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Register_WithAnEmailAlreadyInUse_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(email));

        var response = await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsTokenAtTheTopLevel()
    {
        var (_, email) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "test123##" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("value", out _));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsBadRequest()
    {
        var (_, email) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password1#" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Email or password is incorrect.", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Login_AfterTooManyWrongPasswords_IsLockedEvenWithTheRightOne()
    {
        var (_, email) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = "wrong-password1#" });
        }

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "test123##" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Too many", await MessageAsync(response));
    }

    [Fact]
    public async Task DeleteAccount_EndsTheSessionAndFreesTheEmail()
    {
        var (client, email) = await _factory.CreateSignedInClientAsync();
        var (other, _) = await _factory.CreateSignedInClientAsync();

        var response = await client.PostAsJsonAsync("/api/auth/delete-account", new { password = "test123##" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/workout")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/workout")).StatusCode);
        var again = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(email));
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WithTheWrongPassword_KeepsTheAccountAndLocksAfterFive()
    {
        var (client, _) = await _factory.CreateSignedInClientAsync();

        var first = await client.PostAsJsonAsync("/api/auth/delete-account", new { password = "wrong-password1#" });
        for (var i = 0; i < 4; i++)
        {
            await client.PostAsJsonAsync("/api/auth/delete-account", new { password = "wrong-password1#" });
        }
        var locked = await client.PostAsJsonAsync("/api/auth/delete-account", new { password = "test123##" });

        Assert.Equal(HttpStatusCode.BadRequest, first.StatusCode);
        Assert.Equal("That password isn't right.", await MessageAsync(first));
        Assert.Contains("Too many", await MessageAsync(locked));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/workout")).StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WithoutSigningIn_ReturnsUnauthorized()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/delete-account", new { password = "test123##" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithoutDateOfBirth_ReturnsBadRequest()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(NewEmail(), dateOfBirth: null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Enter your date of birth.", await MessageAsync(response));
    }

    [Fact]
    public async Task Register_ChecksTheMinimumAgeToTheDay()
    {
        var client = _factory.CreateClient();
        var birthday18 = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-18);

        var tooYoung = await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(NewEmail(), dateOfBirth: birthday18.AddDays(1).ToString("yyyy-MM-dd")));
        var justOldEnough = await client.PostAsJsonAsync("/api/auth/register", RuruApiFactory.RegisterBody(NewEmail(), dateOfBirth: birthday18.ToString("yyyy-MM-dd")));

        Assert.Equal(HttpStatusCode.BadRequest, tooYoung.StatusCode);
        Assert.Contains("under-18s", await MessageAsync(tooYoung));
        Assert.Equal(HttpStatusCode.OK, justOldEnough.StatusCode);
    }

    [Fact]
    public async Task Register_PassesTheDateOfBirthToOnboarding()
    {
        var (client, _) = await _factory.CreateSignedInClientAsync();

        var status = await client.GetFromJsonAsync<JsonElement>("/api/onboarding");

        Assert.Equal("1994-06-15", status.GetProperty("answers").GetProperty("dateOfBirth").GetString());
        Assert.False(status.GetProperty("isComplete").GetBoolean());
    }

    [Fact]
    public async Task ForgotPassword_ForUnknownEmail_GivesTheSameAnswerAndSendsNothing()
    {
        var (_, email) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();
        var unknown = NewEmail();

        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var missing = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = unknown });

        Assert.Equal(HttpStatusCode.OK, missing.StatusCode);
        Assert.Equal(await MessageAsync(known), await MessageAsync(missing));
        Assert.DoesNotContain(_factory.Emails.Sent, e => e.To == unknown);
    }

    [Fact]
    public async Task ForgotPassword_WhenTheEmailFails_GivesTheSameAnswer()
    {
        var (_, email) = await _factory.CreateSignedInClientAsync();
        _factory.Emails.Fails = true;
        try
        {
            var response = await _factory.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            _factory.Emails.Fails = false;
        }
    }

    [Fact]
    public async Task ResetPassword_ChangesThePasswordOnceAndEndsOldSessions()
    {
        var (signedIn, email) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var body = ResetBody(email, TokenFromEmail(email));

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", body);
        var again = await client.PostAsJsonAsync("/api/auth/reset-password", body);

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("expired", await MessageAsync(again));
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", new { email, password = "test123##" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { email, password = "new-password1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await signedIn.GetAsync("/api/onboarding")).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_WithSomeoneElsesToken_Fails()
    {
        var (_, mine) = await _factory.CreateSignedInClientAsync();
        var (_, theirs) = await _factory.CreateSignedInClientAsync();
        var client = _factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = mine });

        var response = await client.PostAsJsonAsync("/api/auth/reset-password", ResetBody(theirs, TokenFromEmail(mine)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static object ResetBody(string email, string token) => new { email, token, password = "new-password1", confirmPassword = "new-password1" };

    private string TokenFromEmail(string email)
    {
        var body = _factory.Emails.Sent.Last(e => e.To == email).Body;
        var token = body[(body.IndexOf("&token=", StringComparison.Ordinal) + "&token=".Length)..];
        return Uri.UnescapeDataString(token[..token.IndexOf('\n')]);
    }

    private static async Task<string> MessageAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("message").GetString()!;

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@ruru.test";
}
