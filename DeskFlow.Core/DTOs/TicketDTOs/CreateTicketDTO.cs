using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;
using DeskFlow.Core.Enums;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class CreateTicketDTO
    {

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [EnumDataType(typeof(TicketImpact))]
        public TicketImpact Impact { get; set; }

        [EnumDataType(typeof(TicketUrgency))]
        public TicketUrgency Urgency { get; set; }

        [Required]
        public int CategoryId { get; set; }

        public TicketTypeEnum Type { get; set; } = TicketTypeEnum.Incident;
    }
}
