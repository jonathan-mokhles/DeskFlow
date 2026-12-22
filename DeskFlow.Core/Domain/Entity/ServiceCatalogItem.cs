using DeskFlow.Core.Domain.IdentityEntity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DeskFlow.Core.Domain.Entity
{
    public class ServiceCatalogItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [Required]
        public int SupportGroupId { get; set; }

        public bool RequiresApproval { get; set; }

        [MaxLength(450)]
        public string? ApproverUserId { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(CategoryId))]
        public Category Category { get; set; } = null!;

        [ForeignKey(nameof(SupportGroupId))]
        public SupportGroup SupportGroup { get; set; } = null!;

        [ForeignKey(nameof(ApproverUserId))]
        public ApplicationUser? Approver { get; set; }

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
