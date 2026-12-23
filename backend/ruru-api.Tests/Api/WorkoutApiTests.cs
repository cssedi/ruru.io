using System.Net;
using System.Net.Http.Json;

namespace ruru_api.Tests.Api;

public class WorkoutApiTests : IClassFixture<RuruApiFactory>
{
    private readonly RuruApiFactory _factory;

    public WorkoutApiTests(RuruApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Workouts_WithoutToken_ReturnUnauthorized()
    {
        var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/workout")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/workout", new { name = "Push day" })).StatusCode);
    }

    [Fact]
    public async Task Workouts_AreOnlyVisibleToTheirOwner()
    {
        var (mine, _) = await _factory.CreateSignedInClientAsync();
        var (theirs, _) = await _factory.CreateSignedInClientAsync();

        var created = await mine.PostAsJsonAsync("/api/workout", new { name = "Push day" });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Contains("Push day", await mine.GetStringAsync("/api/workout"));
        Assert.DoesNotContain("Push day", await theirs.GetStringAsync("/api/workout"));
    }
}
