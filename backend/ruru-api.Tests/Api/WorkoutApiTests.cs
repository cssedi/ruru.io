using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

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
    public async Task Workouts_AreSavedInFullAndOnlyForTheirOwner()
    {
        var (mine, _) = await _factory.CreateSignedInClientAsync();
        var (theirs, _) = await _factory.CreateSignedInClientAsync();
        var exercises = await mine.GetFromJsonAsync<JsonElement>("/api/exercise?search=bench");
        var exerciseId = exercises[0].GetProperty("id").GetGuid();

        var created = await mine.PostAsJsonAsync("/api/workout", new
        {
            name = "Push day",
            exercises = new[] { new { exerciseId, sets = new[] { new { weight = 62.5, reps = 8 }, new { weight = 65.0, reps = 6 } } } },
        });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var saved = Assert.Single((await mine.GetFromJsonAsync<JsonElement>("/api/workout")).EnumerateArray());
        var exercise = Assert.Single(saved.GetProperty("exercises").EnumerateArray());
        Assert.Equal(exercises[0].GetProperty("name").GetString(), exercise.GetProperty("name").GetString());
        Assert.Equal(new[] { 62.5m, 65m }, exercise.GetProperty("sets").EnumerateArray().Select(x => x.GetProperty("weight").GetDecimal()));

        var url = $"/api/workout/{saved.GetProperty("id").GetGuid()}";
        Assert.Equal(0, (await theirs.GetFromJsonAsync<JsonElement>("/api/workout")).GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await theirs.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await mine.DeleteAsync(url)).StatusCode);
        Assert.Equal(0, (await mine.GetFromJsonAsync<JsonElement>("/api/workout")).GetArrayLength());
    }
}
