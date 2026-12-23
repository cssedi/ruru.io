namespace ruru_api.DTOs.Workouts;

public class WorkoutSetDto
{
    /// <summary>In kg. 0 for bodyweight.</summary>
    public decimal Weight { get; set; }
    public int Reps { get; set; }
}
