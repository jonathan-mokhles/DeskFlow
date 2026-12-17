using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace DeskFlow.Core.Domain.Entity
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Required]
        public int DefaultSupportGroupId { get; set; }

        [ForeignKey(nameof(DefaultSupportGroupId))]
        public SupportGroup DefaultSupportGroup { get; set; } = null!;

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public ICollection<SLASetting> SLASettings { get; set; } = new List<SLASetting>();
    }
}
