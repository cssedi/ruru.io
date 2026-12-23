using ruru_api.common;
using ruru_api.DTOs.Workouts;

namespace ruru_api.services.WorkoutService;

public interface IWorkoutService
{
    Task<Result<WorkoutResponse>> CreateAsync(Guid userId, CreateWorkoutRequest request);

    /// <summary>
    /// The user's workouts, newest first, <see cref="WorkoutService.PageSize"/> at a time.
    /// Pass the last one's date as <paramref name="before"/> to get the next page.
    /// </summary>
    Task<Result<List<WorkoutResponse>>> GetByUserIdAsync(Guid userId, DateTime? before);
    Task<Result<bool>> DeleteAsync(Guid userId, Guid workoutId);
}
