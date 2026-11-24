using Data;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Website.Middleware
{
    public class SystemStatusMiddleware
    {
        private readonly RequestDelegate _next;

        public SystemStatusMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
        {
            // Текущий статус системы из БД
            var systemStatus = await dbContext.SystemStatuses
                .Where(s => s.IsActive)
                .OrderByDescending(s => s.UpdatedAt)
                .FirstOrDefaultAsync();

            if (systemStatus != null && systemStatus.Mode != SystemMode.Normal)
            {
                // Если режим не штатный, проверяем можно ли показать страницу
                var path = context.Request.Path.Value?.ToLower();

                // Доступ к файлам:
                // - Странице обслуживания
                // - Статическим файлам
                // - API для проверки статуса
                var allowedPaths = new[] {
                    "/system/maintenance",
                    "/system-maintenance",
                    "/css", "/js", "/images", "/lib",
                    "/api/system-status"
                };

                bool isAllowed = allowedPaths.Any(p => path.StartsWith(p));

                if (!isAllowed)
                {
                    // Перенаправление на страницу обслуживания
                    context.Response.Redirect("/System/Maintenance");
                    return;
                }
            }

            await _next(context);
        }
    }
}