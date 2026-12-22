using DeskFlow.Core.DTOs.ServiceCatalogDTOs;

namespace DeskFlow.Core.ServicesContracts
{
    public interface IServiceCatalogService
    {
        Task<IEnumerable<ServiceCatalogItemResponseDTO>> GetAllAsync(bool includeInactive);
        Task<ServiceCatalogItemResponseDTO> GetByIdAsync(int id, bool includeInactive);
        Task<ServiceCatalogItemResponseDTO> CreateAsync(ServiceCatalogItemCreateDTO request);
        Task UpdateAsync(int id, ServiceCatalogItemCreateDTO request);
        Task DeactivateAsync(int id);
    }
}
