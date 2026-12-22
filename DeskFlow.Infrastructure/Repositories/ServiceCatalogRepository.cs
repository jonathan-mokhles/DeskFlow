using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Exceptions;
using DeskFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Infrastructure.Repositories
{
    public class ServiceCatalogRepository : IServiceCatalogRepository
    {
        private readonly ApplicationDbContext _db;

        public ServiceCatalogRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<ServiceCatalogItem>> GetAllAsync(bool includeInactive)
        {
            var query = QueryWithDetails();
            if (!includeInactive)
            {
                query = query.Where(item => item.IsActive
                    && item.SupportGroup.IsActive
                    && (!item.RequiresApproval || (item.Approver != null && item.Approver.IsActive)));
            }

            return await query.OrderBy(item => item.Name).ToListAsync();
        }

        public Task<ServiceCatalogItem?> GetByIdAsync(int id, bool includeInactive)
        {
            var query = QueryWithDetails().Where(item => item.Id == id);
            if (!includeInactive)
            {
                query = query.Where(item => item.IsActive
                    && item.SupportGroup.IsActive
                    && (!item.RequiresApproval || (item.Approver != null && item.Approver.IsActive)));
            }

            return query.FirstOrDefaultAsync();
        }

        public async Task<ServiceCatalogItem> CreateAsync(ServiceCatalogItem item)
        {
            await ValidateReferencesAsync(item);
            await _db.ServiceCatalogItems.AddAsync(item);
            return item;
        }

        public async Task UpdateAsync(ServiceCatalogItem item)
        {
            var existing = await _db.ServiceCatalogItems.FindAsync(item.Id)
                ?? throw new NotFoundException($"Service catalog item {item.Id} was not found.");

            await ValidateReferencesAsync(item);
            existing.Name = item.Name;
            existing.Description = item.Description;
            existing.CategoryId = item.CategoryId;
            existing.SupportGroupId = item.SupportGroupId;
            existing.RequiresApproval = item.RequiresApproval;
            existing.ApproverUserId = item.ApproverUserId;
        }

        private IQueryable<ServiceCatalogItem> QueryWithDetails()
        {
            return _db.ServiceCatalogItems
                .Include(item => item.Category)
                .Include(item => item.SupportGroup)
                .Include(item => item.Approver);
        }

        private async Task ValidateReferencesAsync(ServiceCatalogItem item)
        {
            if (!await _db.Categories.AnyAsync(category => category.Id == item.CategoryId))
            {
                throw new ValidationException($"Category {item.CategoryId} was not found.");
            }

            if (!await _db.SupportGroups.AnyAsync(group => group.Id == item.SupportGroupId && group.IsActive))
            {
                throw new ValidationException($"Active support group {item.SupportGroupId} was not found.");
            }

            if (item.ApproverUserId != null && !await _db.Users.AnyAsync(user => user.Id == item.ApproverUserId && user.IsActive))
            {
                throw new ValidationException($"Active approver {item.ApproverUserId} was not found.");
            }
        }
    }
}
