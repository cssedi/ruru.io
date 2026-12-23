using ruru_api.model;

namespace ruru_api.repositories;

public interface IWorkoutRepository
{
    /// <summary>The user's newest workouts, with exercises and sets. Pass <paramref name="before"/> to get older ones.</summary>
    Task<List<Workout>> GetByUserIdAsync(Guid userId, DateTime? before, int take);

    /// <summary>The workout, or null if it doesn't exist or belongs to someone else.</summary>
    Task<Workout?> GetByIdAsync(Guid id, Guid userId);
    Task AddAsync(Workout workout);
    void Remove(Workout workout);
    Task SaveChangesAsync();
}
