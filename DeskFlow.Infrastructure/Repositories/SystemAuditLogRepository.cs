using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Repositories
{
    public class SystemAuditLogRepository : ISystemAuditLogRepository
    {
        private readonly ApplicationDbContext _db;

        public SystemAuditLogRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public Task CreateAsync(SystemAuditLog auditLog)
        {
            return _db.SystemAuditLogs.AddAsync(auditLog).AsTask();
        }

        public async Task<IReadOnlyCollection<SystemAuditLog>> GetAsync(
            string? entityType,
            string? performedById,
            DateTime? from,
            DateTime? to,
            int pageNumber,
            int pageSize)
        {
            var query = _db.SystemAuditLogs.Include(log => log.PerformedBy).AsQueryable();

            if (!string.IsNullOrWhiteSpace(entityType))
            {
                query = query.Where(log => log.EntityType == entityType);
            }
            if (!string.IsNullOrWhiteSpace(performedById))
            {
                query = query.Where(log => log.PerformedById == performedById);
            }
            if (from.HasValue)
            {
                query = query.Where(log => log.OccurredAt >= from.Value);
            }
            if (to.HasValue)
            {
                query = query.Where(log => log.OccurredAt <= to.Value);
            }

            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 100);

            return await query
                .OrderByDescending(log => log.OccurredAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }
    }
}
