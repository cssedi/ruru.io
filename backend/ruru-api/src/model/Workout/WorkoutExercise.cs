namespace ruru_api.model;

/// <summary>An exercise done in a workout, with its sets. The same exercise can appear twice in one workout.</summary>
public class WorkoutExercise
{
    public Guid Id { get; set; }
    public Guid WorkoutId { get; set; }
    public Workout Workout { get; set; } = null!;
    public Guid ExerciseId { get; set; }
    public Exercise Exercise { get; set; } = null!;

    /// <summary>Position in the workout, from 0.</summary>
    public int Order { get; set; }
    public ICollection<WorkoutSet> Sets { get; init; } = new List<WorkoutSet>();
}
