using System;
using System.Collections.Generic;
using System.Text;
using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.CategoryDTOs;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.ServicesContracts;
using DeskFlow.Core.DTOs.shared;

namespace DeskFlow.Core.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CategoryService(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<CategoryResponseDTO> CreateCategoryAsync(CreateCategoryDTO categoryDTO)
        {
            var category = await _unitOfWork.Category.CreateAsync(categoryDTO.ToEntity());
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "Category",
                Action = "Created",
                NewValue = $"Name: {category.Name}, DefaultSupportGroupId: {category.DefaultSupportGroupId}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();

            return category.ToResponseDto();
        }

        public async Task DeleteCategoryAsync(int Id)
        {
            await _unitOfWork.Category.DeleteAsync(Id);
            await _unitOfWork.CommitAsync();
        }

        public async Task<IEnumerable<CategoryResponseDTO>> GetAllCategoriesAsync()
        {
            var result = await _unitOfWork.Category.GetAllAsync();

            return result.Select(c => c.ToResponseDto());
        }

        public Task UpdateAsync(UpdateCategoryDTO categoryDTO)
        {
            return UpdateAndCommitAsync(categoryDTO);
        }

        private async Task UpdateAndCommitAsync(UpdateCategoryDTO categoryDTO)
        {
            await _unitOfWork.Category.UpdateAsync(categoryDTO.ToEntity());
            await _unitOfWork.CommitAsync();
        }
    }
}
