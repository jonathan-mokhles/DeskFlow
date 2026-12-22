namespace DeskFlow.Core.DTOs.AuditDTOs
{
    public class SystemAuditLogResponseDTO
    {
        public long Id { get; set; }
        public string EntityType { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string PerformedById { get; set; } = string.Empty;
        public string PerformedByName { get; set; } = string.Empty;
        public DateTime OccurredAt { get; set; }
        public string? Reason { get; set; }
    }
}
