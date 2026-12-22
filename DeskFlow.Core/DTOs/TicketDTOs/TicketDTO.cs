using DeskFlow.Core.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class TicketDTO
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public int? ServiceCatalogItemId { get; set; }
        public int? SupportGroupId { get; set; }
        public TicketPriority priority { get; set; }
        public TicketImpact Impact { get; set; }
        public TicketUrgency Urgency { get; set; }
        public DateTime SLAResponseDeadline { get; set; }
        public DateTime SLAResolutionDeadline { get; set; }
        public bool SLAResponseBreached { get; set; }
        public bool SLAResolutionBreached { get; set; }
        public string? AssignedToId { get; set; } = null;
        public string? AssignedToFullname { get; set; }
        public string? ReportedById { get; set; }
        public TicketStatus status { get; set; }
        public TicketTypeEnum Type { get; set; }
    }
}
