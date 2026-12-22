using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public record TicketResponseDTO
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public TicketImpact Impact { get; set; }
        public TicketUrgency Urgency { get; set; }
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string? CategoryName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; } = string.Empty;
        public int? SupportGroupId { get; set; }
        public string? SupportGroupName { get; set; } = string.Empty;
        public int? ServiceCatalogItemId { get; set; }
        public string? ServiceCatalogItemName { get; set; }
        public string? AssignedToName { get; set;}
        public string? ReportedByName { get; set; } = string.Empty;
        public bool SLAResponseBreached { get; set; } = false;
        public bool SLAResolutionBreached { get; set; } = false;
        public DateTime CreatedDate { get; set; }
    }
}
