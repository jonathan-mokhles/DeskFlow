using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.DTOs.CategoryDTOs;

namespace DeskFlow.Core.Mappings
{
    public static class CategoryMappings
    {
        public static Category ToEntity(this CreateCategoryDTO dto)
        {
            return new Category
            {
                Name = dto.Name,
                Description = dto.Description,
                DefaultSupportGroupId = dto.DefaultSupportGroupId
            };
        }

        public static Category ToEntity(this UpdateCategoryDTO dto)
        {
            return new Category
            {
                Id = dto.Id,
                Name = dto.Name,
                Description = dto.Description,
                DefaultSupportGroupId = dto.DefaultSupportGroupId
            };
        }

        public static CategoryResponseDTO ToResponseDto(this Category category)
        {
            return new CategoryResponseDTO
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                DefaultSupportGroupId = category.DefaultSupportGroupId,
                DefaultSupportGroupName = category.DefaultSupportGroup?.Name ?? string.Empty
            };
        }
    }
}
