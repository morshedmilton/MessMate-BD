using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MessMate.Guard
{
    // Blocks a logged-in user whose role is not the one this action allows, e.g. [RoleGuard("MessManager")].
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class RoleGuardAttribute : ActionFilterAttribute
    {
        private readonly string _allowedRole;

        public RoleGuardAttribute(string allowedRole)
        {
            _allowedRole = allowedRole;
        }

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

            var role = context.HttpContext.User.FindFirstValue(ClaimTypes.Role);

            // Ignore case so a small typo in casing does not lock the real manager out.
            if (string.IsNullOrEmpty(role) || string.Equals(role, _allowedRole, StringComparison.OrdinalIgnoreCase) == false)
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Result = new JsonResult(new { message = "Forbidden. This action needs the " + _allowedRole + " role." });
                return;
            }
        }
    }
}
