namespace ruru_api.DTOs.Workouts;

/// <summary>A finished workout. Exercises and sets are saved in the order they're sent.</summary>
public class CreateWorkoutRequest
{
    public string Name { get; set; } = null!;
    public List<CreateWorkoutExercise> Exercises { get; set; } = [];
}

public class CreateWorkoutExercise
{
    public Guid ExerciseId { get; set; }
    public List<WorkoutSetDto> Sets { get; set; } = [];
}
