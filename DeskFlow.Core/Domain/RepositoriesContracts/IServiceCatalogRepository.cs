using DeskFlow.Core.Domain.Entity;

namespace DeskFlow.Core.Domain.RepositoriesContracts
{
    public interface IServiceCatalogRepository
    {
        Task<IEnumerable<ServiceCatalogItem>> GetAllAsync(bool includeInactive);
        Task<ServiceCatalogItem?> GetByIdAsync(int id, bool includeInactive);
        Task<ServiceCatalogItem> CreateAsync(ServiceCatalogItem item);
        Task UpdateAsync(ServiceCatalogItem item);
    }
}
