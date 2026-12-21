using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DeskFlow.Core.Domain.Entity
{
    public class SupportGroupMember
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public int SupportGroupId { get; set; }

        [Required]
        public SupportGroupResponsibility Responsibility { get; set; }

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(SupportGroupId))]
        public SupportGroup SupportGroup { get; set; } = null!;
    }
}
