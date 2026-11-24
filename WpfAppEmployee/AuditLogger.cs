using Data;
using Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace WpfAppEmployee
{
    class AuditLogger
    {
        // Шаблон для записи лога события в журнал аудита
        public static async Task LogAsync(AppDbContext context, int? userId, string action, string entityType, string description, bool isSuccess = true)
        {
            var log = new AuditLog
            {
                Timestamp = DateTime.Now,
                UserId = userId,
                Action = action,
                EntityType = entityType,
                Description = description,
                IsSuccess = isSuccess
            };

            context.AuditLogs.Add(log);
            await context.SaveChangesAsync();
        }
    }
}
