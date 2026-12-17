using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MessMate.Guard
{
    // Blocks anonymous callers before the action runs and keeps the JWT claims ready for the controller.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class JwtAuthGuardAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var identity = context.HttpContext.User.Identity;

            // No Identity at all means the request never carried a readable token.
            if (identity == null || identity.IsAuthenticated == false)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = "Unauthorized. Please log in." });
                return;
            }

            var userIdClaim = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            int userId;

            // A token without a numeric UserId is unusable, so treat it as not logged in instead of throwing.
            if (string.IsNullOrEmpty(userIdClaim) || int.TryParse(userIdClaim, out userId) == false)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = "Unauthorized. The token has no valid UserId claim." });
                return;
            }

            var roleClaim = context.HttpContext.User.FindFirstValue(ClaimTypes.Role);

            // Every endpoint needs a role, so a token with no role is treated as broken.
            if (string.IsNullOrEmpty(roleClaim))
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Result = new JsonResult(new { message = "Unauthorized. The token has no role claim." });
                return;
            }

            // MessId is optional here because a brand-new user has not joined a mess yet.
            var messIdClaim = context.HttpContext.User.FindFirstValue("MessId");
            int messIdValue;
            int? messId = null;

            if (string.IsNullOrEmpty(messIdClaim) == false && int.TryParse(messIdClaim, out messIdValue))
            {
                messId = messIdValue;
            }

            // Controllers read these keys instead of parsing claims again.
            context.HttpContext.Items["UserId"] = userId;
            context.HttpContext.Items["Username"] = context.HttpContext.User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
            context.HttpContext.Items["Role"] = roleClaim;
            context.HttpContext.Items["MessId"] = messId;
        }
    }
}
