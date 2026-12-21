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

            var category = await _unitOfWork.Category.GetByIdAsync(ticketDTO.CategoryId);
            if (category == null)
            {
                throw new ValidationException($"Category {ticketDTO.CategoryId} was not found.");
            }
            if (!category.DefaultSupportGroup.IsActive)
            {
                throw new ValidationException($"The default support group for category {ticketDTO.CategoryId} is inactive.");
            }

            Ticket ticket = ticketDTO.ToEntity();
            ticket.SupportGroupId = category.DefaultSupportGroupId;
            ticket.Priority = priority;
            ticket.Status = ticket.Type == TicketTypeEnum.ServiceRequest ? TicketStatus.Approval : TicketStatus.Open;
            ticket.ReportedById = _currentUser.UserId;
            ticket.CreatedDate = DateTime.UtcNow;
            ticket.LastModifiedDate = DateTime.UtcNow;
            ticket.SLAResolutionDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResolutionTimeMinutes);
            ticket.SLAResponseDeadline = DateTime.UtcNow.AddMinutes(slaSetting.ResponseTimeMinutes);
            ticket.LastModifiedById = _currentUser.UserId;

            await _unitOfWork.Ticket.CreateAsync(ticket);

            TicketAuditLog auditLog = new TicketAuditLog
            {
                Ticket = ticket,
                ChangedById = _currentUser.UserId,
                ChangeType = "Created",
                ChangedDate = ticket.CreatedDate,
                OldValue = null,
                NewValue = $"Title: {ticket.Title}, Description: {ticket.Description}, Type: {ticket.Type}, Impact: {ticket.Impact}, Urgency: {ticket.Urgency}, Priority: {ticket.Priority}, Status: {ticket.Status}, CategoryId: {ticket.CategoryId}"
            };
            await _unitOfWork.TicketAuditLog.CreateAsync(auditLog);
            var groupLeaderEmails = await _unitOfWork.SupportGroup.GetLeaderEmailsAsync(category.DefaultSupportGroupId);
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
                queryParams.AgentUserId = _currentUser.UserId;
                queryParams.AgentSupportGroupIds = await _unitOfWork.SupportGroup.GetGroupIdsForUserAsync(_currentUser.UserId);
            }
            else if (_currentUser.Role == RoleEnum.User)
            {
                queryParams.ReporterId = _currentUser.UserId;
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
            if (existingTicket.CategoryId != updateTicket.CategoryId)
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
            }
            else
            {
                updateTicket.SupportGroupId = existingTicket.SupportGroupId;
            }
            updateTicket.Priority = newPriority;
            updateTicket.LastModifiedById = _currentUser.UserId;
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
                ChangedById = _currentUser.UserId,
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
                LastModifiedById = _currentUser.UserId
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
                ChangedById = _currentUser.UserId,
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
                ChangedById = _currentUser.UserId,
                ChangeType = "Updated Status",
                ChangedDate = DateTime.UtcNow,
                OldValue = ticket.status.ToString(),
                NewValue = ((TicketStatus)statusDTO.NewStatus).ToString(),
                ChangeReason = statusDTO.Comment

            });
            await _unitOfWork.Ticket.UpdateStatus(ticketId, (TicketStatus)statusDTO.NewStatus, _currentUser.UserId);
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

            var currentResponsibility = await _unitOfWork.SupportGroup.GetResponsibilityAsync(_currentUser.UserId, ticket.SupportGroupId.Value);
            if (_currentUser.Role == RoleEnum.Agent && currentResponsibility == null)
            {
                throw new BusinessRuleViolationException("You are not a member of the ticket's support group.");
            }
            if (_currentUser.Role == RoleEnum.Agent &&
                currentResponsibility == SupportGroupResponsibility.Technician &&
                newtechnicianId != _currentUser.UserId)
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
                ChangedById = _currentUser.UserId,
                ChangeType = "Assigned Agent",
                ChangedDate = DateTime.UtcNow,
                OldValue = ticket.AssignedToFullname != null ? ticket.AssignedToFullname : "Unassigned",
                NewValue = NewAssigned.FullName

            });
            await _unitOfWork.Ticket.AssignTechnician(ticketId, newtechnicianId, _currentUser.UserId);
            await _unitOfWork.CommitAsync();
            if(NewAssigned.Id != _currentUser.UserId && !string.IsNullOrEmpty(NewAssigned.Email))
            {
               _backgroundJobService.EnqueueEmail(NewAssigned.Email, "New Ticket Assignment", $"You have been assigned to ticket, With priority: {ticket.priority}. Please check the system for details.");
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
                ChangedById = _currentUser.UserId,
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
