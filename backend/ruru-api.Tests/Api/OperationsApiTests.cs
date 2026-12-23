using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace ruru_api.Tests.Api;

public class OperationsApiTests : IClassFixture<RuruApiFactory>
{
    private readonly RuruApiFactory _factory;

    public OperationsApiTests(RuruApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_WorksWithoutSigningIn()
    {
        var response = await _factory.CreateClient().GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Auth_StopsAfterTooManyRequests_ButTheRestKeepsWorking()
    {
        var client = _factory
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Api:AuthRequestsPerMinute"] = "3" })))
            .CreateClient();
        var login = new { email = "nobody@ruru.test", password = "wrong-password1" };

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/login", login)).StatusCode);
        }

        var blocked = await client.PostAsJsonAsync("/api/auth/login", login);
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.Contains("Too many tries", await blocked.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
    }
}
