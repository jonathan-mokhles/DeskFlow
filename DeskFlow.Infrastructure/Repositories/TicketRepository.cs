using System;
using System.Collections.Generic;
using System.Text;
using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using DeskFlow.Core.Enums;

namespace DeskFlow.Infrastructure.Repositories
{
    public class TicketRepository : ITicketRepository
    {
        private readonly ApplicationDbContext _db;

        public TicketRepository(ApplicationDbContext context)
        {
            _db = context;
        }

        public async Task<Ticket> CreateAsync(Ticket ticket)
        {
            await _db.Tickets.AddAsync(ticket);
            return ticket;
        }

        public async Task<IEnumerable<TicketResponseDTO>> GetAllAsync(TicketQueryParams queryParams)
        {
            var query = _db.Tickets.AsQueryable();
            // Filtering
            if (queryParams.Status is not null)
            {
                query = query.Where(t => (int)t.Status == queryParams.Status);
            }
            if (queryParams.Priority is not null)
            {
                query = query.Where(t => (int)t.Priority == queryParams.Priority);
            }
            if (queryParams.Impact is not null)
            {
                query = query.Where(t => t.Impact == queryParams.Impact.Value);
            }
            if (queryParams.Urgency is not null)
            {
                query = query.Where(t => t.Urgency == queryParams.Urgency.Value);
            }
            if (!string.IsNullOrEmpty(queryParams.AssignedToId))
            {
                query = query.Where(t => t.AssignedToId != null && t.AssignedToId == queryParams.AssignedToId);
            }
            if (!string.IsNullOrEmpty(queryParams.ReporterId))
            {
                query = query.Where(t => t.ReportedById == queryParams.ReporterId);
            }
            if (queryParams.DepartmentId is not null)
            {
                query = query.Where(t => t.ReportedBy.DepartmentId == queryParams.DepartmentId);
            }
            if (queryParams.AgentUserId is not null)
            {
                query = query.Where(t =>
                    t.SupportGroupId.HasValue &&
                    queryParams.AgentSupportGroupIds.Contains(t.SupportGroupId.Value));
            }
            if (queryParams.categoryId is not null)
            {
                query = query.Where(t => t.CategoryId == queryParams.categoryId);
            }
            if (queryParams.SupportGroupId is not null)
            {
                query = query.Where(t => t.SupportGroupId == queryParams.SupportGroupId);
            }
            if (!string.IsNullOrWhiteSpace(queryParams.SearchTerm))
            {
                var search = queryParams.SearchTerm.Trim();
                query = query.Where(t =>
                    t.Title.Contains(search) ||
                    t.Description.Contains(search));
            }
            if (queryParams.CreatedFrom is not null)
            {
                query = query.Where(t => t.CreatedDate >= queryParams.CreatedFrom.Value);
            }
            if (queryParams.CreatedTo is not null)
            {
                query = query.Where(t => t.CreatedDate <= queryParams.CreatedTo.Value);
            }

            query = queryParams.SortBy?.Trim().ToLowerInvariant() switch
            {
                "title" => queryParams.SortDescending ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
                "priority" => queryParams.SortDescending ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
                "status" => queryParams.SortDescending ? query.OrderByDescending(t => t.Status) : query.OrderBy(t => t.Status),
                "createddate" => queryParams.SortDescending ? query.OrderByDescending(t => t.CreatedDate) : query.OrderBy(t => t.CreatedDate),
                _ => queryParams.SortDescending ? query.OrderByDescending(t => t.CreatedDate) : query.OrderByDescending(t => t.CreatedDate)
            };

            queryParams.PageSize = Math.Min(queryParams.PageSize, 100);
            int skip = (queryParams.PageNumber - 1) * queryParams.PageSize;

            return await query.Select(t => new TicketResponseDTO
            {
                Id = t.Id,
                Title = t.Title,
                Impact = t.Impact,
                Urgency = t.Urgency,
                Priority = t.Priority.ToString(),
                Status = t.Status.ToString(),
                Type = t.Type.ToString(),
                AssignedToName = t.AssignedTo != null ? t.AssignedTo.FullName : null,
                ReportedByName = t.ReportedBy != null ? t.ReportedBy.FullName : null,
                SLAResponseBreached = t.SLAResponseBreached,
                SLAResolutionBreached = t.SLAResolutionBreached,
                CategoryName = t.Category != null ? t.Category.Name : null,
                DepartmentName = t.ReportedBy.Department != null ? t.ReportedBy.Department.Name : null,
                SupportGroupId = t.SupportGroupId,
                SupportGroupName = t.SupportGroup != null ? t.SupportGroup.Name : null,
                CreatedDate = t.CreatedDate,
                ServiceCatalogItemId = t.ServiceCatalogItemId,
                ServiceCatalogItemName = t.ServiceCatalogItem != null ? t.ServiceCatalogItem.Name : null
            }).Skip(skip).Take(queryParams.PageSize).ToListAsync();
        }

        public async Task UpdateAsync(Ticket ticket)
        {
            await _db.Tickets.Where(t => t.Id == ticket.Id).ExecuteUpdateAsync(t => t
                .SetProperty(t => t.Title, ticket.Title)
                .SetProperty(t => t.Description, ticket.Description)
                .SetProperty(t => t.Impact, ticket.Impact)
                .SetProperty(t => t.Urgency, ticket.Urgency)
                .SetProperty(t => t.Priority, ticket.Priority)
                .SetProperty(t => t.CategoryId, ticket.CategoryId)
                .SetProperty(t => t.SupportGroupId, ticket.SupportGroupId)
                .SetProperty(t => t.SLAResponseDeadline, ticket.SLAResponseDeadline)
                .SetProperty(t => t.SLAResponseBreached, ticket.SLAResponseBreached)
                .SetProperty(t => t.SLAResolutionDeadline, ticket.SLAResolutionDeadline)
                .SetProperty(t => t.SLAResolutionBreached, ticket.SLAResolutionBreached)
                .SetProperty(t => t.LastModifiedDate, DateTime.UtcNow)
                .SetProperty(t => t.LastModifiedById, ticket.LastModifiedById)
                );
        }

        public Task DeleteAsync(int id)
        {
            _db.Tickets.Remove(new Ticket { Id = id });
            return Task.CompletedTask;
        }

        public async Task<TicketFullResponseDTO?> GetFullTicketAsync(int ticketId)
        {
            return await _db.Tickets.Where(t => t.Id == ticketId).Select(t => new TicketFullResponseDTO
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Impact = t.Impact,
                Urgency = t.Urgency,
                Priority = t.Priority,
                Status = t.Status,
                Type = t.Type,
                CreatedDate = t.CreatedDate,
                AssignedDate = t.AssignedDate,
                ResolvedDate = t.ResolvedDate,
                ClosedDate = t.ClosedDate,
                LastModifiedDate = t.LastModifiedDate,
                SLAResponseDeadline = t.SLAResponseDeadline,
                SLAResponseBreached = t.SLAResponseBreached,
                SLAResolutionDeadline = t.SLAResolutionDeadline,
                SLAResolutionBreached = t.SLAResolutionBreached,
                LastModifiedById = t.LastModifiedById,
                CategoryName = t.Category.Name,
                DepartmentName = t.ReportedBy.Department != null ? t.ReportedBy.Department.Name : string.Empty,
                SupportGroupId = t.SupportGroupId,
                SupportGroupName = t.SupportGroup != null ? t.SupportGroup.Name : string.Empty,
                ServiceCatalogItemId = t.ServiceCatalogItemId,
                ServiceCatalogItemName = t.ServiceCatalogItem != null ? t.ServiceCatalogItem.Name : null,
                ReportedByName = t.ReportedBy.FullName,
                AssignedToName = t.AssignedTo != null ? t.AssignedTo.FullName : null,
                LastModifiedByName = t.LastModifiedBy.FullName
            }).FirstOrDefaultAsync();

        }

        public async Task UpdateStatus(int ticketId, TicketStatus newStatus, string userID)
        {
            await _db.Tickets.Where(t => t.Id == ticketId).ExecuteUpdateAsync(t => t.SetProperty(t => t.Status, newStatus).SetProperty(t => t.LastModifiedById, userID).SetProperty(t => t.LastModifiedDate, DateTime.UtcNow));
        }

        public async Task UpdateImpactUrgencyAsync(Ticket ticket)
        {
            await _db.Tickets.Where(t => t.Id == ticket.Id).ExecuteUpdateAsync(t => t
                .SetProperty(t => t.Impact, ticket.Impact)
                .SetProperty(t => t.Urgency, ticket.Urgency)
                .SetProperty(t => t.Priority, ticket.Priority)
                .SetProperty(t => t.SLAResponseDeadline, ticket.SLAResponseDeadline)
                .SetProperty(t => t.SLAResponseBreached, ticket.SLAResponseBreached)
                .SetProperty(t => t.SLAResolutionDeadline, ticket.SLAResolutionDeadline)
                .SetProperty(t => t.SLAResolutionBreached, ticket.SLAResolutionBreached)
                .SetProperty(t => t.LastModifiedById, ticket.LastModifiedById)
                .SetProperty(t => t.LastModifiedDate, DateTime.UtcNow));
        }

        public async Task AssignTechnician(int ticketId, string technicianId, string userID)
        {
            await _db.Tickets.Where(t => t.Id == ticketId).ExecuteUpdateAsync(t => t.SetProperty(t => t.AssignedToId, technicianId).SetProperty(t => t.LastModifiedById, userID).SetProperty(t => t.LastModifiedDate, DateTime.UtcNow).SetProperty(t => t.AssignedDate, DateTime.UtcNow));
        }

        public async Task ReassignSupportGroupAsync(int ticketId, int supportGroupId, string userId)
        {
            await _db.Tickets.Where(t => t.Id == ticketId).ExecuteUpdateAsync(t => t
                .SetProperty(t => t.SupportGroupId, supportGroupId)
                .SetProperty(t => t.AssignedToId, (string?)null)
                .SetProperty(t => t.AssignedDate, (DateTime?)null)
                .SetProperty(t => t.LastModifiedById, userId)
                .SetProperty(t => t.LastModifiedDate, DateTime.UtcNow));
        }

        public async Task<TicketDTO?> GetTicketAsync(int ticketId)
        {
            return await _db.Tickets
                .Where(t => t.Id == ticketId)
                .Select(t => new TicketDTO
                {
                    Id = t.Id,
                    CategoryId = t.CategoryId,
                    ServiceCatalogItemId = t.ServiceCatalogItemId,
                    SupportGroupId = t.SupportGroupId,
                    priority = t.Priority,
                    Impact = t.Impact,
                    Urgency = t.Urgency,
                    SLAResponseDeadline = t.SLAResponseDeadline,
                    SLAResolutionDeadline = t.SLAResolutionDeadline,
                    SLAResponseBreached = t.SLAResponseBreached,
                    SLAResolutionBreached = t.SLAResolutionBreached,
                    status = t.Status,
                    Type = t.Type,
                    ReportedById = t.ReportedById,
                    AssignedToId = t.AssignedToId,
                    AssignedToFullname = t.AssignedTo != null ? t.AssignedTo.FullName : null
                })
                .FirstOrDefaultAsync();

        }

        public async Task<IEnumerable<TicketAuditHistoryDTO>> GetTicketHisoryAsync(int ticketId)
        {
            return await _db.TicketAuditLog
                .Where(a => a.TicketId == ticketId)
                .Select(a => new TicketAuditHistoryDTO
            {
                ChangeType = a.ChangeType,
                OldValue = a.OldValue,
                NewValue = a.NewValue,
                ChangedByName = a.ChangedBy.FullName,
                ChangedDate = a.ChangedDate,
                ChangeReason = a.ChangeReason
            }).ToListAsync();
        }

        public async Task<TicketUsersEmails> GetTicketUsersEmailsAsync(int ticketId)
        {
            var ticketEmails = await _db.Tickets
                .Where(ticket => ticket.Id == ticketId)
                .Select(ticket => new
                {
                    ReporterEmail = ticket.ReportedBy.Email ?? string.Empty,
                    TechnicianEmail = ticket.AssignedTo != null ? ticket.AssignedTo.Email ?? string.Empty : string.Empty,
                    ticket.SupportGroupId
                })
                .FirstOrDefaultAsync();

            if (ticketEmails == null)
            {
                return new TicketUsersEmails();
            }

            var leaderEmails = ticketEmails.SupportGroupId.HasValue
                ? await _db.SupportGroupMembers
                    .Where(member => member.SupportGroupId == ticketEmails.SupportGroupId.Value &&
                                     member.Responsibility == SupportGroupResponsibility.Leader &&
                                     member.SupportGroup.IsActive &&
                                     member.User.Email != null)
                    .Select(member => member.User.Email!)
                    .ToListAsync()
                : new List<string>();

            return new TicketUsersEmails
            {
                ReporterEmail = ticketEmails.ReporterEmail,
                TechnicianEmail = ticketEmails.TechnicianEmail,
                SupportGroupLeaderEmails = leaderEmails
            };
        }


        public async Task<IEnumerable<int>> GetTicketIdsResponseDeadlineBreachedAsync()
        {
            return await _db.Tickets
                .Where(t => !t.SLAResponseBreached && t.SLAResponseDeadline < DateTime.UtcNow && (t.Status == TicketStatus.Open || t.Status == TicketStatus.Approval))
                .Select(t => t.Id)
                .ToListAsync();
                
        }

        public async Task<IEnumerable<int>> GetTicketIdsResolutionDeadlineBreachedAsync()
        {
            return await _db.Tickets
                .Where(t => !t.SLAResolutionBreached && t.SLAResolutionDeadline < DateTime.UtcNow && t.Status != TicketStatus.Canceled && t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed)
                .Select(t => t.Id)
                .ToListAsync();
        }

        public async Task UpdateSLAResponseBreachedStatus(int ticketId)
        {
            await _db.Tickets.Where(t => t.Id == ticketId).ExecuteUpdateAsync(t => t.SetProperty(t => t.SLAResponseBreached, true));
        }

        public async Task UpdateSLAResolutionStatus(int ticketId)
        {
            await _db.Tickets.Where(t => t.Id == ticketId).ExecuteUpdateAsync(t => t.SetProperty(t => t.SLAResolutionBreached, true));
        }
    }
}
