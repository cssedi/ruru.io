using ruru_api.common;
using ruru_api.DTOs.Workouts;
using ruru_api.model;
using ruru_api.repositories;
using ruru_api.repositories.ExerciseRepository;

namespace ruru_api.services.WorkoutService;

public class WorkoutService : IWorkoutService
{
    public const int PageSize = 20;

    private const int MaxNameLength = 100;
    private const int MaxExercises = 50;
    private const int MaxSets = 50;
    private const decimal MaxWeight = 1000;
    private const int MaxReps = 1000;

    private readonly IWorkoutRepository _repository;
    private readonly IExerciseRepository _exerciseRepository;

    public WorkoutService(IWorkoutRepository repository, IExerciseRepository exerciseRepository)
    {
        _repository = repository;
        _exerciseRepository = exerciseRepository;
    }

    public async Task<Result<WorkoutResponse>> CreateAsync(Guid userId, CreateWorkoutRequest request)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Result<WorkoutResponse>.Failure(errors);
        }

        var ids = request.Exercises.Select(e => e.ExerciseId).Distinct().ToList();
        var names = (await _exerciseRepository.GetByIdsAsync(ids)).ToDictionary(e => e.Id, e => e.Name);
        if (names.Count != ids.Count)
        {
            return Result<WorkoutResponse>.Failure("One of the exercises isn't in the catalogue. Reload the page and try again.");
        }

        var workout = new Workout
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Date = DateTime.UtcNow,
            UserId = userId,
            WorkoutExercises = request.Exercises.Select((e, position) => new WorkoutExercise
            {
                Id = Guid.NewGuid(),
                ExerciseId = e.ExerciseId,
                Order = position,
                Sets = e.Sets.Select((s, setPosition) => new WorkoutSet
                {
                    Id = Guid.NewGuid(),
                    Order = setPosition,
                    Weight = s.Weight,
                    Reps = s.Reps,
                }).ToList(),
            }).ToList(),
        };
        await _repository.AddAsync(workout);
        await _repository.SaveChangesAsync();

        return Result<WorkoutResponse>.Success(ToResponse(workout, e => names[e.ExerciseId]));
    }

    public async Task<Result<List<WorkoutResponse>>> GetByUserIdAsync(Guid userId, DateTime? before)
    {
        // PostgreSQL only compares UTC times; a query string can arrive as local time.
        var workouts = await _repository.GetByUserIdAsync(userId, before?.ToUniversalTime(), PageSize);

        return Result<List<WorkoutResponse>>.Success(workouts.Select(w => ToResponse(w, e => e.Exercise.Name)).ToList());
    }

    public async Task<Result<bool>> DeleteAsync(Guid userId, Guid workoutId)
    {
        var workout = await _repository.GetByIdAsync(workoutId, userId);
        if (workout is null)
        {
            return Result<bool>.Failure("We couldn't find that workout.");
        }

        _repository.Remove(workout);
        await _repository.SaveChangesAsync();

        return Result<bool>.Success(true);
    }

    private static List<string> Validate(CreateWorkoutRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.Name)) errors.Add("Give the workout a name.");
        else if (request.Name.Trim().Length > MaxNameLength) errors.Add($"Keep the workout name under {MaxNameLength} characters.");

        if (request.Exercises.Count is 0 or > MaxExercises || request.Exercises.Any(e => e.Sets.Count is 0 or > MaxSets))
        {
            errors.Add($"A workout needs 1 to {MaxExercises} exercises, each with 1 to {MaxSets} sets.");
        }

        var sets = request.Exercises.SelectMany(e => e.Sets).ToList();
        if (sets.Any(s => s.Weight is < 0 or > MaxWeight)) errors.Add($"Weight must be between 0 and {MaxWeight} kg.");
        if (sets.Any(s => s.Reps is < 1 or > MaxReps)) errors.Add($"Reps must be between 1 and {MaxReps}.");

        return errors;
    }

    private static WorkoutResponse ToResponse(Workout workout, Func<WorkoutExercise, string> exerciseName) => new()
    {
        Id = workout.Id,
        Name = workout.Name,
        Date = workout.Date,
        Exercises = workout.WorkoutExercises.OrderBy(e => e.Order).Select(e => new WorkoutExerciseResponse
        {
            ExerciseId = e.ExerciseId,
            Name = exerciseName(e),
            Sets = e.Sets.OrderBy(s => s.Order).Select(s => new WorkoutSetDto { Weight = s.Weight, Reps = s.Reps }).ToList(),
        }).ToList(),
    };
}
