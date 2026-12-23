using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ruru_api.common;
using ruru_api.DTOs.Workouts;
using ruru_api.services.WorkoutService;

namespace ruru_api.controller
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class WorkoutController : ControllerBase
    {
        private readonly IWorkoutService _workoutService;

        public WorkoutController(IWorkoutService workoutService)
        {
            _workoutService = workoutService;
        }

        [HttpGet]
        public async Task<IActionResult> GetWorkouts([FromQuery] DateTime? before)
        {
            var result = await _workoutService.GetByUserIdAsync(User.GetUserId(), before);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        [HttpPost]
        public async Task<IActionResult> CreateWorkout(CreateWorkoutRequest dto)
        {
            var result = await _workoutService.CreateAsync(User.GetUserId(), dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteWorkout(Guid id)
        {
            var result = await _workoutService.DeleteAsync(User.GetUserId(), id);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return NoContent();
        }
    }
}
