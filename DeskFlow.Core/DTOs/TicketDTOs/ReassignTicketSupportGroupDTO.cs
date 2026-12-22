using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class ReassignTicketSupportGroupDTO
    {
        [Range(1, int.MaxValue)]
        public int NewSupportGroupId { get; set; }

        [MaxLength(1000)]
        public string? Reason { get; set; }
    }
}
