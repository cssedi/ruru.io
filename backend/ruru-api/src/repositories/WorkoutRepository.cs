using Microsoft.EntityFrameworkCore;
using ruru_api.data;
using ruru_api.model;

namespace ruru_api.repositories;

public class WorkoutRepository : IWorkoutRepository
{
    private readonly RuruDbContext _context;

    public WorkoutRepository(RuruDbContext context)
    {
        _context = context;
    }

    public Task<List<Workout>> GetByUserIdAsync(Guid userId, DateTime? before, int take)
    {
        var query = _context.Workout.AsNoTracking().Where(w => w.UserId == userId);

        if (before is not null)
        {
            query = query.Where(w => w.Date < before);
        }

        return query
            .OrderByDescending(w => w.Date)
            .Take(take)
            .Include(w => w.WorkoutExercises).ThenInclude(we => we.Exercise)
            .Include(w => w.WorkoutExercises).ThenInclude(we => we.Sets)
            .ToListAsync();
    }

    public Task<Workout?> GetByIdAsync(Guid id, Guid userId) =>
        _context.Workout.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);

    public async Task AddAsync(Workout workout)
    {
        await _context.Workout.AddAsync(workout);
    }

    public void Remove(Workout workout) => _context.Workout.Remove(workout);

    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
