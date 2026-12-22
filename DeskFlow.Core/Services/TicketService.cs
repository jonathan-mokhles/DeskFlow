using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Domain.Rules;
using DeskFlow.Core.DTOs.shared;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Core.Exceptions;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.ServicesContracts;
using DeskFlow.Core.ServicesContracts.Abstractions;
using System.ComponentModel.DataAnnotations;
using System.Net.NetworkInformation;

namespace DeskFlow.Core.Services
{
    public class TicketService : ITicketService
    {
        IUnitOfWork _unitOfWork;
        IIdentityService _identityService;
        IBackgroundJobService _backgroundJobService;
        ICurrentUserService _currentUser;
        public TicketService(IUnitOfWork unitOfWork, IIdentityService identityService, IBackgroundJobService backgroundJobService, ICurrentUserService currentUserService)
        {
            _unitOfWork = unitOfWork;
            _identityService = identityService;
            _backgroundJobService = backgroundJobService;
            _currentUser = currentUserService;
        }


        public async Task<Ticket> CreateTicketAsync(CreateTicketDTO ticketDTO)
        {
            ValidateImpactAndUrgency(ticketDTO.Impact, ticketDTO.Urgency);
            if (!Enum.IsDefined(typeof(TicketTypeEnum), ticketDTO.Type))
            {
                throw new BusinessRuleViolationException($"Invalid ticket type: {ticketDTO.Type}.");
            }

            TicketPriority priority = PriorityCalculationRules.Calculate(ticketDTO.Impact, ticketDTO.Urgency);
            SLASetting? slaSetting = await _unitOfWork.SLASetting.GetByPriorityAsync((int)priority);
            if (slaSetting == null)
            {
                throw new ValidationException($"SLA settings not found for priority {priority}.");
            }

            ServiceCatalogItem? catalogItem = null;
            Category? category = null;
            if (ticketDTO.Type == TicketTypeEnum.ServiceRequest)
            {
                if (ticketDTO.ServiceCatalogItemId is not int catalogItemId)
                {
                    throw new ValidationException("A service catalog item is required for service requests.");
                }

                catalogItem = await _unitOfWork.ServiceCatalog.GetByIdAsync(catalogItemId, includeInactive: false);
                if (catalogItem == null)
                {
                    throw new ValidationException($"Active service catalog item {catalogItemId} was not found.");
                }
                if (!catalogItem.SupportGroup.IsActive)
                {
                    throw new ValidationException($"The support group for service catalog item {catalogItemId} is inactive.");
                }
                if (catalogItem.RequiresApproval && catalogItem.Approver?.IsActive != true)
                {
                    throw new ValidationException($"The approver for service catalog item {catalogItemId} is inactive or unavailable.");
                }
            }
            else
            {
                if (ticketDTO.ServiceCatalogItemId.HasValue)
                {
                    throw new ValidationException("A service catalog item can only be supplied for service requests.");
                }
                if (ticketDTO.CategoryId is not int categoryId)
                {
                    throw new ValidationException("A category is required for incidents.");
                }

                category = await _unitOfWork.Category.GetByIdAsync(categoryId);
                if (category == null)
                {
                    throw new ValidationException($"Category {categoryId} was not found.");
                }
                if (!category.DefaultSupportGroup.IsActive)
                {
                    throw new ValidationException($"The default support group for category {categoryId} is inactive.");
                }
            }

            Ticket ticket = ticketDTO.ToEntity();
            ticket.CategoryId = catalogItem?.CategoryId ?? category!.Id;
            ticket.SupportGroupId = catalogItem?.SupportGroupId ?? category!.DefaultSupportGroupId;
            ticket.ServiceCatalogItemId = catalogItem?.Id;
            ticket.Priority = priority;
            ticket.Status = catalogItem?.RequiresApproval == true ? TicketStatus.Approval : TicketStatus.Open;
            ticket.ReportedById = _currentUser.Id;
            ticket.CreatedDate = DateTime.UtcNow;
            ticket.LastModifiedDate = DateTime.UtcNow;
            ticket.SLAResolutionDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResolutionTimeMinutes);
            ticket.SLAResponseDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResponseTimeMinutes);
            ticket.LastModifiedById = _currentUser.Id;

            await _unitOfWork.Ticket.CreateAsync(ticket);

            TicketAuditLog auditLog = new TicketAuditLog
            {
                Ticket = ticket,
                ChangedById = _currentUser.Id,
                ChangeType = "Created",
                ChangedDate = ticket.CreatedDate,
                OldValue = null,
                NewValue = $"Title: {ticket.Title}, Type: {ticket.Type}, ServiceCatalogItemId: {ticket.ServiceCatalogItemId}, Impact: {ticket.Impact}, Urgency: {ticket.Urgency}, Priority: {ticket.Priority}, Status: {ticket.Status}, CategoryId: {ticket.CategoryId}"
            };
            await _unitOfWork.TicketAuditLog.CreateAsync(auditLog);
            var groupLeaderEmails = await _unitOfWork.SupportGroup.GetLeaderEmailsAsync(ticket.SupportGroupId!.Value);
            await _unitOfWork.CommitAsync();
            foreach (var email in groupLeaderEmails)
            {
                _backgroundJobService.EnqueueEmail(email, "New Ticket Created", $"A new ticket has been created with ID {ticket.Id}. Please check the system for details.");
            }


            return ticket;

        }

        public async Task<IEnumerable<TicketResponseDTO>> GetAllTicketsAsync(TicketQueryParams queryParams)
        {
            if (_currentUser.Role == RoleEnum.Agent)
            {
                queryParams.AgentUserId = _currentUser.Id;
                queryParams.AgentSupportGroupIds = await _unitOfWork.SupportGroup.GetGroupIdsForUserAsync(_currentUser.Id);
            }
            else if (_currentUser.Role == RoleEnum.User)
            {
                queryParams.ReporterId = _currentUser.Id;
            }
            return await _unitOfWork.Ticket.GetAllAsync(queryParams);
        }

        public async Task UpdateTicketAsync(Ticket updateTicket)
        {
            ValidateImpactAndUrgency(updateTicket.Impact, updateTicket.Urgency);
            var existingTicket = await _unitOfWork.Ticket.GetTicketAsync(updateTicket.Id);
            if (existingTicket == null)
            {
                throw new TicketNotFoundException();
            }

            TicketPriority newPriority = PriorityCalculationRules.Calculate(updateTicket.Impact, updateTicket.Urgency);
            if (existingTicket.Type == TicketTypeEnum.ServiceRequest)
            {
                if (existingTicket.CategoryId != updateTicket.CategoryId)
                {
                    throw new BusinessRuleViolationException("A service request's catalog category cannot be changed.");
                }
                updateTicket.SupportGroupId = existingTicket.SupportGroupId;
            }
            else if (existingTicket.CategoryId != updateTicket.CategoryId)
            {
                var category = await _unitOfWork.Category.GetByIdAsync(updateTicket.CategoryId);
                if (category == null)
                {
                    throw new ValidationException($"Category {updateTicket.CategoryId} was not found.");
                }
                if (!category.DefaultSupportGroup.IsActive)
                {
                    throw new ValidationException($"The default support group for category {updateTicket.CategoryId} is inactive.");
                }
                updateTicket.SupportGroupId = category.DefaultSupportGroupId;
                existingTicket.AssignedToId = null; // Unassign the technician if the support group changes
            }
            else if(updateTicket.SupportGroupId != existingTicket.SupportGroupId)
            {
                updateTicket.SupportGroupId = existingTicket.SupportGroupId;
                existingTicket.AssignedToId = null; // Unassign the technician if the support group changes
            }
            updateTicket.Priority = newPriority;
            updateTicket.LastModifiedById = _currentUser.Id;
            updateTicket.SLAResponseDeadline = existingTicket.SLAResponseDeadline;
            updateTicket.SLAResolutionDeadline = existingTicket.SLAResolutionDeadline;
            updateTicket.SLAResponseBreached = existingTicket.SLAResponseBreached;
            updateTicket.SLAResolutionBreached = existingTicket.SLAResolutionBreached;

            if (existingTicket.priority != newPriority)
            {
                SLASetting? slaSetting = await _unitOfWork.SLASetting.GetByPriorityAsync((int)newPriority);
                if (slaSetting == null)
                {
                    throw new ValidationException($"SLA settings not found for priority {newPriority}.");
                }

                updateTicket.SLAResponseDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResponseTimeMinutes);
                updateTicket.SLAResolutionDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResolutionTimeMinutes);
                updateTicket.SLAResponseBreached = false;
                updateTicket.SLAResolutionBreached = false;
            }

            await _unitOfWork.TicketAuditLog.CreateAsync(new TicketAuditLog
            {
                TicketId = updateTicket.Id,
                ChangedById = _currentUser.Id,
                ChangeType = "Updated Ticket",
                ChangedDate = DateTime.UtcNow,
                OldValue = $"CategoryId: {existingTicket.CategoryId}, SupportGroupId: {existingTicket.SupportGroupId}, Impact: {existingTicket.Impact}, Urgency: {existingTicket.Urgency}, Priority: {existingTicket.priority}",
                NewValue = $"CategoryId: {updateTicket.CategoryId}, SupportGroupId: {updateTicket.SupportGroupId}, Impact: {updateTicket.Impact}, Urgency: {updateTicket.Urgency}, Priority: {newPriority}"
            });
            await _unitOfWork.Ticket.UpdateAsync(updateTicket);
            await _unitOfWork.CommitAsync();
        }

        public async Task<TicketFullResponseDTO> GetTicketByIdAsync(int ticketId)
        {
            var ticket =  await _unitOfWork.Ticket.GetFullTicketAsync(ticketId);
            if (ticket == null)
            {
                throw new TicketNotFoundException();
            }
            return ticket;
        }

        public async Task UpdateTicketImpactUrgencyAsync(int ticketId, TicketImpactUrgencyUpdateDTO updateDTO)
        {
            ValidateImpactAndUrgency(updateDTO.Impact, updateDTO.Urgency);
            TicketDTO? currentTicket = await _unitOfWork.Ticket.GetTicketAsync(ticketId);
            if (currentTicket == null)
            {
                throw new TicketNotFoundException();
            }

            TicketPriority newPriority = PriorityCalculationRules.Calculate(updateDTO.Impact, updateDTO.Urgency);
            if (currentTicket.Impact == updateDTO.Impact && currentTicket.Urgency == updateDTO.Urgency)
            {
                return;
            }

            Ticket ticket = new Ticket
            {
                Id = ticketId,
                Impact = updateDTO.Impact,
                Urgency = updateDTO.Urgency,
                Priority = newPriority,
                SLAResponseDeadline = currentTicket.SLAResponseDeadline,
                SLAResolutionDeadline = currentTicket.SLAResolutionDeadline,
                SLAResponseBreached = currentTicket.SLAResponseBreached,
                SLAResolutionBreached = currentTicket.SLAResolutionBreached,
                LastModifiedById = _currentUser.Id
            };

            if (currentTicket.priority != newPriority)
            {
                SLASetting? slaSetting = await _unitOfWork.SLASetting.GetByPriorityAsync((int)newPriority);
                if (slaSetting == null)
                {
                    throw new ValidationException($"SLA settings not found for priority {newPriority}.");
                }

                ticket.SLAResponseDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResponseTimeMinutes);
                ticket.SLAResolutionDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResolutionTimeMinutes);
                ticket.SLAResponseBreached = false;
                ticket.SLAResolutionBreached = false;
            }

            await _unitOfWork.TicketAuditLog.CreateAsync(new TicketAuditLog
            {
                TicketId = ticketId,
                ChangedById = _currentUser.Id,
                ChangeType = "Updated Impact and Urgency",
                ChangedDate = DateTime.UtcNow,
                OldValue = $"Impact: {currentTicket.Impact}, Urgency: {currentTicket.Urgency}, Priority: {currentTicket.priority}",
                NewValue = $"Impact: {updateDTO.Impact}, Urgency: {updateDTO.Urgency}, Priority: {newPriority}"
            });

            await _unitOfWork.Ticket.UpdateImpactUrgencyAsync(ticket);
            await _unitOfWork.CommitAsync();
        }

        public async Task UpdateTicketStatus(int ticketId, TicketUpdateStatusDTO statusDTO)
        {
            TicketDTO? ticket =  await _unitOfWork.Ticket.GetTicketAsync(ticketId);
            RoleEnum Role = _currentUser.Role;
            if (ticket == null)
            {
                throw new TicketNotFoundException();
            }

            if (!Enum.IsDefined(typeof(TicketStatus), statusDTO.NewStatus))
            {
                throw new BusinessRuleViolationException($"Invalid ticket status: {statusDTO.NewStatus}.");
            }

            if (Role != RoleEnum.Admin && !TicketStatusRules.IsAllowed(ticket.Type, ticket.status, (TicketStatus)statusDTO.NewStatus, Role))
            {
                throw new BusinessRuleViolationException($"User with role {_currentUser.Role} is not allowed to change status from {ticket.status} to {(TicketStatus)statusDTO.NewStatus}.");
            }

            await _unitOfWork.TicketAuditLog.CreateAsync(new TicketAuditLog
            {
                TicketId = ticketId,
                ChangedById = _currentUser.Id,
                ChangeType = "Updated Status",
                ChangedDate = DateTime.UtcNow,
                OldValue = ticket.status.ToString(),
                NewValue = ((TicketStatus)statusDTO.NewStatus).ToString(),
                ChangeReason = statusDTO.Comment

            });
            await _unitOfWork.Ticket.UpdateStatus(ticketId, (TicketStatus)statusDTO.NewStatus, _currentUser.Id);
            await _unitOfWork.CommitAsync();
            await SendEmail((TicketStatus)statusDTO.NewStatus, ticketId);
        }

        public async Task AssignTechnician(int ticketId, string newtechnicianId)
        {
            TicketDTO? ticket = await _unitOfWork.Ticket.GetTicketAsync(ticketId);
            if (ticket == null)
            {
                throw new TicketNotFoundException();
            }
            if (!ticket.SupportGroupId.HasValue)
            {
                throw new BusinessRuleViolationException("The ticket is not assigned to a support group.");
            }

            var currentResponsibility = await _unitOfWork.SupportGroup.GetResponsibilityAsync(_currentUser.Id, ticket.SupportGroupId.Value);
            if (_currentUser.Role == RoleEnum.Agent && currentResponsibility == null)
            {
                throw new BusinessRuleViolationException("You are not a member of the ticket's support group.");
            }
            if (_currentUser.Role == RoleEnum.Agent &&
                currentResponsibility == SupportGroupResponsibility.Technician &&
                newtechnicianId != _currentUser.Id)
            {
                throw new BusinessRuleViolationException("Only support group leaders can assign tickets to other agents.");
            }

            ApplicationUser? NewAssigned = await _identityService.FindByIdAsync(newtechnicianId);
            if (NewAssigned == null)
            {
                throw new NotFoundException("Agent not found.");
            }
            var assignedRoles = await _identityService.GetUserRolesAsync(NewAssigned);
            if (!NewAssigned.IsActive || !assignedRoles.Contains(nameof(RoleEnum.Agent), StringComparer.OrdinalIgnoreCase))
            {
                throw new BusinessRuleViolationException("Only active Agents can be assigned to support group tickets.");
            }
            if (!await _unitOfWork.SupportGroup.IsMemberAsync(newtechnicianId, ticket.SupportGroupId.Value))
            {
                throw new BusinessRuleViolationException("The selected agent is not a member of the ticket's support group.");
            }

            await _unitOfWork.TicketAuditLog.CreateAsync(new TicketAuditLog
            {
                TicketId = ticketId,
                ChangedById = _currentUser.Id,
                ChangeType = "Assigned Agent",
                ChangedDate = DateTime.UtcNow,
                OldValue = ticket.AssignedToFullname != null ? ticket.AssignedToFullname : "Unassigned",
                NewValue = NewAssigned.FullName

            });
            await _unitOfWork.Ticket.AssignTechnician(ticketId, newtechnicianId, _currentUser.Id);
            await _unitOfWork.CommitAsync();
            if(NewAssigned.Id != _currentUser.Id && !string.IsNullOrEmpty(NewAssigned.Email))
            {
               _backgroundJobService.EnqueueEmail(NewAssigned.Email, "New Ticket Assignment", $"You have been assigned to ticket, With priority: {ticket.priority}. Please check the system for details.");
            }
        }

        public async Task ReassignSupportGroupAsync(int ticketId, ReassignTicketSupportGroupDTO reassignDTO)
        {
            TicketDTO? ticket = await _unitOfWork.Ticket.GetTicketAsync(ticketId);
            if (ticket == null)
            {
                throw new TicketNotFoundException();
            }
            if (!ticket.SupportGroupId.HasValue)
            {
                throw new BusinessRuleViolationException("The ticket is not assigned to a support group.");
            }

            if (_currentUser.Role != RoleEnum.Admin && _currentUser.Role != RoleEnum.Agent)
            {
                throw new BusinessRuleViolationException("Only administrators and support group leaders can reassign tickets.");
            }

            if (_currentUser.Role == RoleEnum.Agent)
            {
                var currentResponsibility = await _unitOfWork.SupportGroup.GetResponsibilityAsync(
                    _currentUser.Id,
                    ticket.SupportGroupId.Value);

                if (currentResponsibility != SupportGroupResponsibility.Leader)
                {
                    throw new BusinessRuleViolationException("Only support group leaders can reassign tickets.");
                }
            }

            if (ticket.SupportGroupId.Value == reassignDTO.NewSupportGroupId)
            {
                throw new BusinessRuleViolationException("The ticket is already assigned to the selected support group.");
            }

            SupportGroup? oldGroup = await _unitOfWork.SupportGroup.GetByIdAsync(ticket.SupportGroupId.Value);
            SupportGroup? newGroup = await _unitOfWork.SupportGroup.GetByIdAsync(reassignDTO.NewSupportGroupId);
            if (oldGroup == null)
            {
                throw new NotFoundException("Current support group not found.");
            }
            if (newGroup == null)
            {
                throw new NotFoundException("Target support group not found.");
            }
            if (!newGroup.IsActive)
            {
                throw new BusinessRuleViolationException("The target support group is inactive.");
            }

            TicketUsersEmails usersEmails = await _unitOfWork.Ticket.GetTicketUsersEmailsAsync(ticketId);

            await _unitOfWork.TicketAuditLog.CreateAsync(new TicketAuditLog
            {
                TicketId = ticketId,
                ChangedById = _currentUser.Id,
                ChangeType = "Reassigned Support Group",
                ChangedDate = DateTime.UtcNow,
                OldValue = $"SupportGroupId: {oldGroup.Id}, SupportGroup: {oldGroup.Name}",
                NewValue = $"SupportGroupId: {newGroup.Id}, SupportGroup: {newGroup.Name}; Assigned agent cleared",
                ChangeReason = reassignDTO.Reason
            });

            await _unitOfWork.Ticket.ReassignSupportGroupAsync(ticketId, newGroup.Id, _currentUser.Id);
            await _unitOfWork.CommitAsync();

            IReadOnlyCollection<string> newLeaderEmails = await _unitOfWork.SupportGroup.GetLeaderEmailsAsync(newGroup.Id);
            var notificationEmails = usersEmails.SupportGroupLeaderEmails
                .Concat(newLeaderEmails)
                .Where(email => !string.IsNullOrWhiteSpace(email))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!string.IsNullOrEmpty(usersEmails.TechnicianEmail))
            {
                notificationEmails.Add(usersEmails.TechnicianEmail);
            }

            foreach (string email in notificationEmails.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                _backgroundJobService.EnqueueEmail(
                    email,
                    "Ticket Reassigned",
                    $"Ticket {ticketId} was reassigned from {oldGroup.Name} to {newGroup.Name}. The individual agent assignment was cleared.");
            }
        }

        public async Task DeleteTicket(int ticketId)
        {
            TicketDTO? ticket = await _unitOfWork.Ticket.GetTicketAsync(ticketId);
            if (ticket == null)
            {
                throw new TicketNotFoundException();
            }
            TicketAuditLog auditLog = new TicketAuditLog
            {
                TicketId = ticketId,
                ChangedById = _currentUser.Id,
                ChangeType = "Deleted",
                ChangedDate = DateTime.UtcNow,
                OldValue = $"Priority: {ticket.priority}, Status: {ticket.status}",
                NewValue = null
            };
            await _unitOfWork.TicketAuditLog.CreateAsync(auditLog);
            await _unitOfWork.Ticket.DeleteAsync(ticketId);
            await _unitOfWork.CommitAsync();
        }

        public async Task<IEnumerable<TicketAuditHistoryDTO>> GetTicketHistoryAsync(int ticketId)
        {
            return await _unitOfWork.Ticket.GetTicketHisoryAsync(ticketId);
        }

        public async Task UpdateSLAStatusesAsync()
        {
            var responseBreachedTicketIds = await _unitOfWork.Ticket.GetTicketIdsResponseDeadlineBreachedAsync();
            foreach (var ticketId in responseBreachedTicketIds)
            {
                var emails = await _unitOfWork.Ticket.GetTicketUsersEmailsAsync(ticketId);
                await _unitOfWork.Ticket.UpdateSLAResponseBreachedStatus(ticketId);
                if (!string.IsNullOrEmpty(emails.TechnicianEmail))
                {
                    _backgroundJobService.EnqueueEmail(emails.TechnicianEmail, "SLA Response Breached", "The SLA response time for your ticket has been breached.");
                }
                foreach (var email in emails.SupportGroupLeaderEmails)
                {
                    _backgroundJobService.EnqueueEmail(email, "SLA Response Breached", "The SLA response time for a ticket in your support group has been breached.");
                }
            }
            var resolutionBreachedTicketIds = await _unitOfWork.Ticket.GetTicketIdsResolutionDeadlineBreachedAsync();
            foreach (var ticketId in resolutionBreachedTicketIds)
            {
                var emails = await _unitOfWork.Ticket.GetTicketUsersEmailsAsync(ticketId);
                await _unitOfWork.Ticket.UpdateSLAResolutionStatus(ticketId);
                foreach (var email in emails.SupportGroupLeaderEmails)
                {
                    _backgroundJobService.EnqueueEmail(email, "SLA Resolution Breached", "The SLA resolution time for a ticket in your support group has been breached.");
                }
                if(!string.IsNullOrEmpty(emails.TechnicianEmail))
                {
                    _backgroundJobService.EnqueueEmail(emails.TechnicianEmail, "SLA Resolution Breached", "The SLA resolution time for your ticket has been breached.");
                }
            }
        }

        private static void ValidateImpactAndUrgency(TicketImpact impact, TicketUrgency urgency)
        {
            if (!Enum.IsDefined(typeof(TicketImpact), impact))
            {
                throw new BusinessRuleViolationException($"Invalid ticket impact: {impact}.");
            }

            if (!Enum.IsDefined(typeof(TicketUrgency), urgency))
            {
                throw new BusinessRuleViolationException($"Invalid ticket urgency: {urgency}.");
            }
        }

        private async Task SendEmail(TicketStatus status,int ticketId)
        {
            TicketUsersEmails? usersEmails = await _unitOfWork.Ticket.GetTicketUsersEmailsAsync(ticketId);
            if (usersEmails == null)
            {
                return;
            }
            switch (status)
            {
                case TicketStatus.Resolved:
                    if (!string.IsNullOrEmpty(usersEmails.ReporterEmail))
                    {
                        _backgroundJobService.EnqueueEmail(usersEmails.ReporterEmail, "Ticket Resolved", $"Your ticket with ID {ticketId} has been resolved. Please check the system for details.");
                        return;
                    }
                    break;
                case TicketStatus.Canceled:
                    if (!string.IsNullOrEmpty(usersEmails.ReporterEmail))
                    {
                        _backgroundJobService.EnqueueEmail(usersEmails.ReporterEmail, "Ticket Canceled", $"Your ticket with ID {ticketId} has been canceled. Please check the system for details.");
                    }
                    if (!string.IsNullOrEmpty(usersEmails.TechnicianEmail))
                    {
                        _backgroundJobService.EnqueueEmail(usersEmails.TechnicianEmail, "Ticket Canceled", $"Ticket with ID {ticketId} has been canceled. Please check the system for details.");
                    }
                    break;
                default:
                    return;
            }
        }


    }
}
