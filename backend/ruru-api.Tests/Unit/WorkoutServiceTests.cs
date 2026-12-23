using ruru_api.DTOs.Workouts;
using ruru_api.model;
using ruru_api.services.WorkoutService;
using ruru_api.Tests.Fakes;

namespace ruru_api.Tests.Unit;

public class WorkoutServiceTests
{
    private readonly FakeWorkoutRepository _repository = new();
    private readonly FakeExerciseRepository _exercises = new();
    private readonly WorkoutService _service;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _bench = Guid.NewGuid();
    private readonly Guid _dip = Guid.NewGuid();

    public WorkoutServiceTests()
    {
        _exercises.Exercises.Add(new Exercise { Id = _bench, Name = "Bench press", Equipment = "Barbell" });
        _exercises.Exercises.Add(new Exercise { Id = _dip, Name = "Bench dip", Equipment = "Body Only" });
        _service = new WorkoutService(_repository, _exercises);
    }

    [Fact]
    public async Task Create_SavesExercisesAndSetsInOrder()
    {
        var request = new CreateWorkoutRequest
        {
            Name = "  Push day ",
            Exercises =
            [
                new() { ExerciseId = _bench, Sets = [Set(60, 8), Set(72.5m, 6)] },
                new() { ExerciseId = _dip, Sets = [Set(0, 12)] },
                new() { ExerciseId = _bench, Sets = [Set(40, 15)] },
            ],
        };

        var result = await _service.CreateAsync(_userId, request);

        Assert.True(result.Succeeded);
        Assert.Equal("Push day", result.Value!.Name);
        Assert.Equal(DateTimeKind.Utc, result.Value.Date.Kind);
        Assert.Equal(new[] { "Bench press", "Bench dip", "Bench press" }, result.Value.Exercises.Select(e => e.Name));
        Assert.Equal(new[] { 60m, 72.5m }, result.Value.Exercises[0].Sets.Select(s => s.Weight));
        Assert.Equal(_userId, Assert.Single(_repository.Workouts).UserId);
        Assert.Equal(1, _repository.SaveCount);
    }

    [Theory]
    [InlineData("", 60, 8)]
    [InlineData("   ", 60, 8)]
    [InlineData("Push day", -1, 8)]
    [InlineData("Push day", 1001, 8)]
    [InlineData("Push day", 60, 0)]
    [InlineData("Push day", 60, 1001)]
    public async Task Create_WithInvalidDetails_FailsWithoutSaving(string name, int weight, int reps)
    {
        var result = await _service.CreateAsync(_userId, Request(name, Set(weight, reps)));

        Assert.False(result.Succeeded);
        Assert.Empty(_repository.Workouts);
        Assert.Equal(0, _repository.SaveCount);
    }

    [Fact]
    public async Task Create_WithoutExercisesOrSets_Fails()
    {
        Assert.False((await _service.CreateAsync(_userId, new CreateWorkoutRequest { Name = "Push day" })).Succeeded);
        Assert.False((await _service.CreateAsync(_userId, Request("Push day"))).Succeeded);
    }

    [Fact]
    public async Task Create_WithAnExerciseNotInTheCatalogue_Fails()
    {
        var request = new CreateWorkoutRequest { Name = "Push day", Exercises = [new() { ExerciseId = Guid.NewGuid(), Sets = [Set(60, 8)] }] };

        var result = await _service.CreateAsync(_userId, request);

        Assert.False(result.Succeeded);
        Assert.Empty(_repository.Workouts);
    }

    [Fact]
    public async Task Get_ReturnsOnlyThatUsersWorkoutsNewestFirst()
    {
        AddWorkout("Older", 2);
        AddWorkout("Newer", 1);
        AddWorkout("Someone else's", 1, Guid.NewGuid());

        var result = await _service.GetByUserIdAsync(_userId, null);

        Assert.Equal(new[] { "Newer", "Older" }, result.Value!.Select(w => w.Name));
    }

    [Fact]
    public async Task Get_PagesThroughOlderWorkoutsWithoutGapsOrRepeats()
    {
        for (var day = 1; day <= WorkoutService.PageSize + 3; day++) AddWorkout($"Day {day}", day);

        var first = (await _service.GetByUserIdAsync(_userId, null)).Value!;
        var second = (await _service.GetByUserIdAsync(_userId, first[^1].Date)).Value!;

        Assert.Equal(WorkoutService.PageSize, first.Count);
        Assert.Equal(new[] { "Day 21", "Day 22", "Day 23" }, second.Select(w => w.Name));
    }

    [Fact]
    public async Task Delete_RemovesOnlyTheUsersOwnWorkout()
    {
        var mine = AddWorkout("Mine", 1);
        var theirs = AddWorkout("Theirs", 1, Guid.NewGuid());

        Assert.False((await _service.DeleteAsync(_userId, theirs.Id)).Succeeded);
        Assert.True((await _service.DeleteAsync(_userId, mine.Id)).Succeeded);
        Assert.Equal(theirs.Id, Assert.Single(_repository.Workouts).Id);
    }

    private Workout AddWorkout(string name, int daysAgo, Guid? userId = null)
    {
        var workout = new Workout { Id = Guid.NewGuid(), Name = name, Date = DateTime.UtcNow.AddDays(-daysAgo), UserId = userId ?? _userId };
        _repository.Workouts.Add(workout);
        return workout;
    }

    private CreateWorkoutRequest Request(string name, params WorkoutSetDto[] sets) =>
        new() { Name = name, Exercises = [new() { ExerciseId = _bench, Sets = [.. sets] }] };

    private static WorkoutSetDto Set(decimal weight, int reps) => new() { Weight = weight, Reps = reps };
}
