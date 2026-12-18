using MessMate.BLL.DTOs.Meal;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/meals")]
    public class MealController : ControllerBase
    {
        private readonly IMealService _mealService;

        public MealController(IMealService mealService)
        {
            _mealService = mealService;
        }

        [HttpPost]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> Create(CreateMealDto dto)
        {
            // The guards filled Items from the JWT; the body never supplies who or which mess.
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealResult result = await _mealService.CreateMealAsync(userId, messId, dto);

            if (result.Success == false)
            {
                return ErrorResponse(result);
            }

            return StatusCode(StatusCodes.Status201Created, result.Meal);
        }

        [HttpGet]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> GetByMonth([FromQuery] string? month)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealResult result = await _mealService.GetMealsAsync(messId, month);

            if (result.Success == false)
            {
                return ErrorResponse(result);
            }

            return Ok(result.Meals);
        }

        [HttpPut("{id}")]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> Update(int id, UpdateMealDto dto)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);
            string role = Convert.ToString(HttpContext.Items["Role"]) ?? string.Empty;

            // The role goes to the service because a member edits only their own entry, a manager anyone's.
            MealResult result = await _mealService.UpdateMealAsync(userId, messId, role, id, dto);

            if (result.Success == false)
            {
                return ErrorResponse(result);
            }

            return Ok(result.Meal);
        }

        [HttpDelete("{id}")]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Delete(int id)
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealResult result = await _mealService.DeleteMealAsync(messId, id);

            if (result.Success == false)
            {
                return ErrorResponse(result);
            }

            return Ok(new { message = result.Message });
        }

        private IActionResult ErrorResponse(MealResult result)
        {
            // One place maps the result flags to 404, 403 or 400.
            if (result.NotFound)
            {
                return NotFound(new { message = result.Message });
            }

            if (result.Forbidden)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message });
            }

            return BadRequest(new { message = result.Message });
        }
    }
}
