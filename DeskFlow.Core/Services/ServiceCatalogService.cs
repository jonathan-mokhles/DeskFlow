using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.ServiceCatalogDTOs;
using DeskFlow.Core.Exceptions;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.Services
{
    public class ServiceCatalogService : ServicesContracts.IServiceCatalogService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ServiceCatalogService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<ServiceCatalogItemResponseDTO>> GetAllAsync(bool includeInactive)
        {
            var items = await _unitOfWork.ServiceCatalog.GetAllAsync(includeInactive);
            return items.Select(ToResponse);
        }

        public async Task<ServiceCatalogItemResponseDTO> GetByIdAsync(int id, bool includeInactive)
        {
            var item = await _unitOfWork.ServiceCatalog.GetByIdAsync(id, includeInactive)
                ?? throw new NotFoundException($"Service catalog item {id} was not found.");
            return ToResponse(item);
        }

        public async Task<ServiceCatalogItemResponseDTO> CreateAsync(ServiceCatalogItemCreateDTO request)
        {
            Validate(request);
            var item = ToEntity(request);
            await _unitOfWork.ServiceCatalog.CreateAsync(item);
            await _unitOfWork.CommitAsync();
            var createdItem = await _unitOfWork.ServiceCatalog.GetByIdAsync(item.Id, includeInactive: false)
                ?? throw new InvalidOperationException($"Created service catalog item {item.Id} could not be reloaded.");
            return ToResponse(createdItem);
        }

        public async Task UpdateAsync(int id, ServiceCatalogItemCreateDTO request)
        {
            Validate(request);
            if (await _unitOfWork.ServiceCatalog.GetByIdAsync(id, includeInactive: true) == null)
            {
                throw new NotFoundException($"Service catalog item {id} was not found.");
            }

            var item = ToEntity(request);
            item.Id = id;
            await _unitOfWork.ServiceCatalog.UpdateAsync(item);
            await _unitOfWork.CommitAsync();
        }

        public async Task DeactivateAsync(int id)
        {
            var item = await _unitOfWork.ServiceCatalog.GetByIdAsync(id, includeInactive: true)
                ?? throw new NotFoundException($"Service catalog item {id} was not found.");
            if (!item.IsActive)
            {
                return;
            }

            item.IsActive = false;
            await _unitOfWork.CommitAsync();
        }

        private static void Validate(ServiceCatalogItemCreateDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ValidationException("A service catalog item name is required.");
            }

            if (request.RequiresApproval && string.IsNullOrWhiteSpace(request.ApproverUserId))
            {
                throw new ValidationException("An approver is required when approval is enabled.");
            }

            if (!request.RequiresApproval && request.ApproverUserId != null)
            {
                throw new ValidationException("An approver cannot be set when approval is disabled.");
            }
        }

        private static ServiceCatalogItem ToEntity(ServiceCatalogItemCreateDTO request)
        {
            return new ServiceCatalogItem
            {
                Name = request.Name.Trim(),
                Description = request.Description,
                CategoryId = request.CategoryId,
                SupportGroupId = request.SupportGroupId,
                RequiresApproval = request.RequiresApproval,
                ApproverUserId = request.ApproverUserId
            };
        }

        private static ServiceCatalogItemResponseDTO ToResponse(ServiceCatalogItem item)
        {
            return new ServiceCatalogItemResponseDTO
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                CategoryId = item.CategoryId,
                CategoryName = item.Category?.Name ?? string.Empty,
                SupportGroupId = item.SupportGroupId,
                SupportGroupName = item.SupportGroup?.Name ?? string.Empty,
                RequiresApproval = item.RequiresApproval,
                ApproverUserId = item.ApproverUserId,
                ApproverName = item.Approver?.FullName,
                IsActive = item.IsActive
            };
        }
    }
}
