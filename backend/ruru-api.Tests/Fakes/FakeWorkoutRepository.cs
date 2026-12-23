using ruru_api.model;
using ruru_api.repositories;

namespace ruru_api.Tests.Fakes;

/// <summary>In-memory stand-in for WorkoutRepository.</summary>
public class FakeWorkoutRepository : IWorkoutRepository
{
    public List<Workout> Workouts { get; } = [];
    public int SaveCount { get; private set; }

    public Task<List<Workout>> GetByUserIdAsync(Guid userId, DateTime? before, int take) =>
        Task.FromResult(Workouts
            .Where(w => w.UserId == userId && (before is null || w.Date < before))
            .OrderByDescending(w => w.Date)
            .Take(take)
            .ToList());

    public Task<Workout?> GetByIdAsync(Guid id, Guid userId) =>
        Task.FromResult(Workouts.FirstOrDefault(w => w.Id == id && w.UserId == userId));

    public Task AddAsync(Workout workout)
    {
        Workouts.Add(workout);
        return Task.CompletedTask;
    }

    public void Remove(Workout workout) => Workouts.Remove(workout);

    public Task SaveChangesAsync()
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
