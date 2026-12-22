using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;

namespace DeskFlow.Core.Mappings
{
    public static class TicketMappings
    {
        public static Ticket ToEntity(this CreateTicketDTO dto)
        {
            return new Ticket
            {
                Title = dto.Title,
                Description = dto.Description,
                Impact = dto.Impact,
                Urgency = dto.Urgency,
                CategoryId = dto.CategoryId.GetValueOrDefault(),
                Type = dto.Type,
                ServiceCatalogItemId = dto.ServiceCatalogItemId
            };
        }

        public static Ticket ToEntity(this UpdateTicketDTO dto)
        {
            return new Ticket
            {
                Id = dto.Id,
                Title = dto.Title,
                Description = dto.Description,
                Impact = dto.Impact,
                Urgency = dto.Urgency,
                CategoryId = dto.CategoryId
            };
        }

        public static TicketDTO ToTicketDto(this Ticket ticket)
        {
            return new TicketDTO
            {
                Id = ticket.Id,
                CategoryId = ticket.CategoryId,
                ServiceCatalogItemId = ticket.ServiceCatalogItemId,
                SupportGroupId = ticket.SupportGroupId,
                priority = ticket.Priority,
                Impact = ticket.Impact,
                Urgency = ticket.Urgency,
                SLAResponseDeadline = ticket.SLAResponseDeadline,
                SLAResolutionDeadline = ticket.SLAResolutionDeadline,
                SLAResponseBreached = ticket.SLAResponseBreached,
                SLAResolutionBreached = ticket.SLAResolutionBreached,
                Type = ticket.Type,
                AssignedToId = ticket.AssignedToId,
                AssignedToFullname = ticket.AssignedTo?.FullName,
                ReportedById = ticket.ReportedById,
                status = ticket.Status
            };
        }

        public static TicketResponseDTO ToResponseDto(this Ticket ticket)
        {
            return new TicketResponseDTO
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Impact = ticket.Impact,
                Urgency = ticket.Urgency,
                Priority = ticket.Priority.ToString(),
                Status = ticket.Status.ToString(),
                Type = ticket.Type.ToString(),
                CategoryName = ticket.Category?.Name ?? string.Empty,
                DepartmentName = ticket.ReportedBy?.Department?.Name ?? string.Empty,
                SupportGroupId = ticket.SupportGroupId,
                SupportGroupName = ticket.SupportGroup?.Name ?? string.Empty,
                ServiceCatalogItemId = ticket.ServiceCatalogItemId,
                ServiceCatalogItemName = ticket.ServiceCatalogItem?.Name,
                AssignedToName = ticket.AssignedTo?.FullName,
                ReportedByName = ticket.ReportedBy?.FullName ?? string.Empty,
                SLAResponseBreached = ticket.SLAResponseBreached,
                SLAResolutionBreached = ticket.SLAResolutionBreached
            };
        }

        public static TicketFullResponseDTO ToFullResponseDto(this Ticket ticket)
        {
            return new TicketFullResponseDTO
            {
                Id = ticket.Id,
                Title = ticket.Title,
                Description = ticket.Description,
                Impact = ticket.Impact,
                Urgency = ticket.Urgency,
                Priority = ticket.Priority,
                Status = ticket.Status,
                Type = ticket.Type,
                CreatedDate = ticket.CreatedDate,
                AssignedDate = ticket.AssignedDate,
                ResolvedDate = ticket.ResolvedDate,
                ClosedDate = ticket.ClosedDate,
                LastModifiedDate = ticket.LastModifiedDate,
                SLAResponseDeadline = ticket.SLAResponseDeadline,
                SLAResponseBreached = ticket.SLAResponseBreached,
                SLAResolutionDeadline = ticket.SLAResolutionDeadline,
                SLAResolutionBreached = ticket.SLAResolutionBreached,
                LastModifiedById = ticket.LastModifiedById,
                CategoryName = ticket.Category?.Name ?? string.Empty,
                DepartmentName = ticket.ReportedBy?.Department?.Name ?? string.Empty,
                SupportGroupId = ticket.SupportGroupId,
                SupportGroupName = ticket.SupportGroup?.Name ?? string.Empty,
                ServiceCatalogItemId = ticket.ServiceCatalogItemId,
                ServiceCatalogItemName = ticket.ServiceCatalogItem?.Name,
                ReportedByName = ticket.ReportedBy?.FullName ?? string.Empty,
                AssignedToName = ticket.AssignedTo?.FullName,
                LastModifiedByName = ticket.LastModifiedBy?.FullName ?? string.Empty
            };
        }

        public static TicketAuditHistoryDTO ToHistoryDto(this TicketAuditLog auditLog)
        {
            return new TicketAuditHistoryDTO
            {
                ChangeType = auditLog.ChangeType,
                OldValue = auditLog.OldValue,
                NewValue = auditLog.NewValue,
                ChangedByName = auditLog.ChangedBy?.FullName ?? string.Empty,
                ChangedDate = auditLog.ChangedDate,
                ChangeReason = auditLog.ChangeReason
            };
        }
    }
}
