namespace ruru_api.DTOs.Workouts;

public class WorkoutResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = null!;
    public DateTime Date { get; init; }
    public List<WorkoutExerciseResponse> Exercises { get; init; } = [];
}

public class WorkoutExerciseResponse
{
    public Guid ExerciseId { get; init; }
    public string Name { get; init; } = null!;
    public List<WorkoutSetDto> Sets { get; init; } = [];
}
