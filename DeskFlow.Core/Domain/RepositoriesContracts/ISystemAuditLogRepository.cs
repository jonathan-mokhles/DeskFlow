using DeskFlow.Core.Domain.Entity;

namespace DeskFlow.Core.Domain.RepositoriesContracts
{
    public interface ISystemAuditLogRepository
    {
        Task CreateAsync(SystemAuditLog auditLog);
        Task<IReadOnlyCollection<SystemAuditLog>> GetAsync(
            string? entityType,
            string? performedById,
            DateTime? from,
            DateTime? to,
            int pageNumber,
            int pageSize);
    }
}
