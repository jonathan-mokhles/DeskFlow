namespace DeskFlow.Core.DTOs.ServiceCatalogDTOs
{
    public class ServiceCatalogItemResponseDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int SupportGroupId { get; set; }
        public string SupportGroupName { get; set; } = string.Empty;
        public bool RequiresApproval { get; set; }
        public string? ApproverUserId { get; set; }
        public string? ApproverName { get; set; }
        public bool IsActive { get; set; }
    }
}
