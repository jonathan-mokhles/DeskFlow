using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.DTOs.ServiceCatalogDTOs
{
    public class ServiceCatalogItemCreateDTO
    {
        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        [Range(1, int.MaxValue)]
        public int SupportGroupId { get; set; }

        public bool RequiresApproval { get; set; }

        public string? ApproverUserId { get; set; }
    }
}
