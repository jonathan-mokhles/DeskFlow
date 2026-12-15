using System.ComponentModel.DataAnnotations;
using DeskFlow.Core.Enums;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class TicketImpactUrgencyUpdateDTO
    {
        [EnumDataType(typeof(TicketImpact))]
        public TicketImpact Impact { get; set; }

        [EnumDataType(typeof(TicketUrgency))]
        public TicketUrgency Urgency { get; set; }
    }
}
