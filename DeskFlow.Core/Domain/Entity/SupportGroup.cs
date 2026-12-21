using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.Domain.Entity
{
    public class SupportGroup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<SupportGroupMember> Members { get; set; } = new List<SupportGroupMember>();
        public ICollection<Category> Categories { get; set; } = new List<Category>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
