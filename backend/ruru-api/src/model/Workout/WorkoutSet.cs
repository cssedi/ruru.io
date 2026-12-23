namespace ruru_api.model;

public class WorkoutSet
{
    public Guid Id { get; set; }
    public Guid WorkoutExerciseId { get; set; }
    public WorkoutExercise WorkoutExercise { get; set; } = null!;

    /// <summary>Position in the exercise, from 0.</summary>
    public int Order { get; set; }

    /// <summary>In kg. 0 for bodyweight.</summary>
    public decimal Weight { get; set; }
    public int Reps { get; set; }
}
