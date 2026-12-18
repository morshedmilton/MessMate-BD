using MessMate.BLL.DTOs.Meal;
using MessMate.BLL.Services;
using MessMate.Guard;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/mealoff")]
    public class MealOffController : ControllerBase
    {
        private readonly IMealOffService _mealOffService;

        public MealOffController(IMealOffService mealOffService)
        {
            _mealOffService = mealOffService;
        }

        [HttpPost]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> Create(CreateMealOffDto dto)
        {
            int userId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealOffResult result = await _mealOffService.CreateMealOffAsync(userId, messId, dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return StatusCode(StatusCodes.Status201Created, result.Request);
        }

        [HttpGet]
        [JwtAuthGuard]
        [MessMemberGuard]
        public async Task<IActionResult> GetAll()
        {
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealOffResult result = await _mealOffService.GetMealOffsAsync(messId);

            return Ok(result.Requests);
        }

        [HttpPut("{id}/review")]
        [JwtAuthGuard]
        [MessMemberGuard]
        [RoleGuard("MessManager")]
        public async Task<IActionResult> Review(int id, ReviewMealOffDto dto)
        {
            int managerUserId = Convert.ToInt32(HttpContext.Items["UserId"]);
            int messId = Convert.ToInt32(HttpContext.Items["MessId"]);

            MealOffResult result = await _mealOffService.ReviewMealOffAsync(managerUserId, messId, id, dto);

            if (result.Success == false)
            {
                if (result.NotFound)
                {
                    return NotFound(new { message = result.Message });
                }

                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Request);
        }
    }
}
