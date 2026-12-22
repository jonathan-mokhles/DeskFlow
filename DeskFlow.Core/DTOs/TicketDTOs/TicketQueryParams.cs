using DeskFlow.Core.DTOs.shared;
using DeskFlow.Core.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Text;

namespace DeskFlow.Core.DTOs.TicketDTOs
{
    public class TicketQueryParams : PaginationParams
    {
        public int? Status { get; set; }
        public int? Priority { get; set; }
        public TicketImpact? Impact { get; set; }
        public TicketUrgency? Urgency { get; set; }
        public int? DepartmentId { get; set; }
        public int? categoryId { get; set; }
        public int? SupportGroupId { get; set; }
        public string? SearchTerm { get; set; }
        public DateTime? CreatedFrom { get; set; }
        public DateTime? CreatedTo { get; set; }
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; }
        public string? ReporterId { get; set; }
        public string? AssignedToId { get; set; }

        [JsonIgnore]
        [BindNever]
        public string? AgentUserId { get; set; }

        [JsonIgnore]
        [BindNever]
        public IReadOnlyCollection<int> AgentSupportGroupIds { get; set; } = Array.Empty<int>();

        //public string? SortBy
        //public bool IsDecs { get; set; }
    }
}
