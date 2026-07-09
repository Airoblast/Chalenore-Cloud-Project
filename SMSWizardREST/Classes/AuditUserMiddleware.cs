using DataBase;
using System.Security.Claims;

namespace SMSWizardREST.Classes
{
    public class AuditUserMiddleware
    {
        private readonly RequestDelegate _next;

        public AuditUserMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var userId = context.User?.FindFirst("UserID")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                clsDatabase.CurrentUserID.Value = userId;
            }
            else
            {
                clsDatabase.CurrentUserID.Value = "System";
            }

            await _next(context);
        }
    }

    public static class AuditUserMiddlewareExtensions
    {
        public static IApplicationBuilder UseAuditUser(this IApplicationBuilder builder)
        {
            return builder.UseMiddleware<AuditUserMiddleware>();
        }
    }
}
