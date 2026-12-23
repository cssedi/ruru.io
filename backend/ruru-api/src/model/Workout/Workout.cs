namespace ruru_api.model;

/// <summary>One finished training session.</summary>
public class Workout
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;

    /// <summary>When it was saved, in UTC.</summary>
    public DateTime Date { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public ICollection<WorkoutExercise> WorkoutExercises { get; init; } = new List<WorkoutExercise>();
}
