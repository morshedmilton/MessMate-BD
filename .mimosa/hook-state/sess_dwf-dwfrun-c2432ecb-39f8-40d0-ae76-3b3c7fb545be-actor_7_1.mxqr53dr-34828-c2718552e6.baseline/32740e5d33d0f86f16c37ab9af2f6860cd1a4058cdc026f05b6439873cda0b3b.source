using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MessMate.Guard
{
    // Blocks mess data actions (meal, bazar, bill) for a user who has not joined a mess yet.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class MessMemberGuardAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var identity = context.HttpContext.User.Identity;

            // Filters have no guaranteed order, so this guard checks the login itself too.
            if (identity == null || identity.IsAuthenticated == false)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = "Unauthorized. Please log in." });
                return;
            }

            var messIdClaim = context.HttpContext.User.FindFirstValue("MessId");
            int messId;

            // A missing or non-numeric claim means the user never joined a mess.
            if (string.IsNullOrEmpty(messIdClaim) || int.TryParse(messIdClaim, out messId) == false)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Result = new JsonResult(new { message = "You have not joined a mess yet." });
                return;
            }

            // Keep the parsed value ready for the controller, under the same key JwtAuthGuard uses.
            context.HttpContext.Items["MessId"] = messId;
        }
    }
}
