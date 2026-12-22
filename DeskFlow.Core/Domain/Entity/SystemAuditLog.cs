using DeskFlow.Core.Domain.IdentityEntity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DeskFlow.Core.Domain.Entity
{
    public class SystemAuditLog
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string EntityType { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? EntityId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Action { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? OldValue { get; set; }

        [MaxLength(2000)]
        public string? NewValue { get; set; }

        [Required]
        public string PerformedById { get; set; } = string.Empty;

        [Required]
        public DateTime OccurredAt { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }

        [ForeignKey(nameof(PerformedById))]
        public ApplicationUser PerformedBy { get; set; } = null!;
    }
}
