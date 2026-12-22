using AutoFixture;
using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.shared;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Core.Exceptions;
using DeskFlow.Core.Services;
using DeskFlow.Core.ServicesContracts;
using DeskFlow.Core.ServicesContracts.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Tests.UnitTests
{
    public class TicketServiceTests
    {
        Mock<IUnitOfWork> _unitOfWork;
        Mock<ISupportGroupRepository> _supportGroup;
        Mock<IIdentityService> _identityService;
        Mock<IBackgroundJobService> _backgroundJob;
        Mock<ICurrentUserService> _currentUserService;
        ITicketService _ticketService;
        Fixture _fixture;


        public TicketServiceTests()
        {
            _unitOfWork = new Mock<IUnitOfWork>();
            _supportGroup = new Mock<ISupportGroupRepository>();
            _unitOfWork.SetupGet(x => x.SupportGroup).Returns(_supportGroup.Object);
            _identityService = new Mock<IIdentityService>();
            _backgroundJob = new Mock<IBackgroundJobService>();
            _currentUserService = new Mock<ICurrentUserService>();
            _ticketService = new TicketService(_unitOfWork.Object, _identityService.Object, _backgroundJob.Object, _currentUserService.Object);
            _fixture = new Fixture();
            _fixture.Behaviors.OfType<ThrowingRecursionBehavior>()
                .ToList()
                .ForEach(b => _fixture.Behaviors.Remove(b));
            _fixture.Behaviors.Add(new OmitOnRecursionBehavior());
        }

        #region CreateTicket

        [Fact]
        public async Task CreteTicket_WithMissingSLA_ThrowValidationException()
        {
            CreateTicketDTO ticketDTO = new CreateTicketDTO
            {
                Title = "Issue",
                Description = "Details",
                CategoryId = 1,
                Impact = TicketImpact.Low,
                Urgency = TicketUrgency.Low
            };
            _unitOfWork.Setup(x => x.SLASetting.GetByPriorityAsync((int)TicketPriority.Low)).ReturnsAsync((SLASetting)null);


            var act = async  () => await _ticketService.CreateTicketAsync(ticketDTO);
             await act.Should().ThrowAsync<ValidationException>();
        }

        [Fact]
        public async Task CreteTicket_WithValidData_AddTicket()
        {
            var ticketDTO = new CreateTicketDTO
            {
                Title = "Issue",
                Description = "Details",
                CategoryId = 1,
                Impact = TicketImpact.High,
                Urgency = TicketUrgency.High
            };
            var SLA = new SLASetting
            {
                Priority = TicketPriority.Critical,
                ResponseTimeMinutes = 30,
                ResolutionTimeMinutes = 240
            };
            TicketUsersEmails ticketUsersEmails = new TicketUsersEmails
            {
                SupportGroupLeaderEmails = new[] { "leader@example.com" },
                TechnicianEmail = "tech@example.com",
                ReporterEmail = "reporter",
            };
            Ticket ticket = new Ticket
            {
                Title = ticketDTO.Title,
                Description = ticketDTO.Description,
                Impact = ticketDTO.Impact,
                Urgency = ticketDTO.Urgency,
                Priority = TicketPriority.Critical,
                Status = TicketStatus.Open,
                CategoryId = ticketDTO.CategoryId!.Value,
                ReportedById = "userId",
                CreatedDate = DateTime.UtcNow,
                LastModifiedDate = DateTime.UtcNow,
                SLAResolutionDeadline = DateTime.UtcNow.AddMinutes(SLA.ResolutionTimeMinutes),
                SLAResponseDeadline = DateTime.UtcNow.AddMinutes(SLA.ResponseTimeMinutes),
                LastModifiedById = "userId"

            };
            TicketAuditLog audit = new TicketAuditLog
            {
                TicketId = ticket.Id,
                ChangedById = "userId",
                ChangeType = "Created",
                ChangedDate = ticket.CreatedDate,
                OldValue = null,
                NewValue = $"Title: {ticket.Title}, Description: {ticket.Description}, Priority: {ticket.Priority}, Status: {ticket.Status}, CategoryId: {ticket.CategoryId}"
            };


            _unitOfWork.Setup(x =>  x.SLASetting.GetByPriorityAsync(It.IsAny<int>())).ReturnsAsync(SLA);
            _unitOfWork.Setup(x => x.Ticket.CreateAsync(It.IsAny<Ticket>())).ReturnsAsync(ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(audit);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);
            _unitOfWork.Setup(x => x.Category.GetByIdAsync(ticketDTO.CategoryId!.Value))
                .ReturnsAsync(new Category { Id = ticketDTO.CategoryId!.Value, DefaultSupportGroupId = 1, DefaultSupportGroup = new SupportGroup { Id = 1, IsActive = true } });
            _supportGroup.Setup(x => x.GetLeaderEmailsAsync(1))
                .ReturnsAsync(ticketUsersEmails.SupportGroupLeaderEmails);
            _backgroundJob.Setup(x => x.EnqueueEmail(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()));


            Ticket createdTicket = await _ticketService.CreateTicketAsync(ticketDTO);
            createdTicket.Impact.Should().Be(TicketImpact.High);
            createdTicket.Urgency.Should().Be(TicketUrgency.High);
            createdTicket.Priority.Should().Be(TicketPriority.Critical);
            createdTicket.SupportGroupId.Should().Be(1);
            _unitOfWork.Verify(x => x.Ticket.CreateAsync(It.IsAny<Ticket>()),Times.Once);
            _unitOfWork.Verify(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()),Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(),Times.Once);
            _backgroundJob.Verify(x => x.EnqueueEmail(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),Times.Once);


        }

        [Fact]
        public async Task CreateTicket_ServiceRequestStartsInApproval()
        {
            var request = new CreateTicketDTO
            {
                Title = "Software access",
                Description = "Request access to the finance application",
                Impact = TicketImpact.Medium,
                Urgency = TicketUrgency.Medium,
                ServiceCatalogItemId = 7,
                Type = TicketTypeEnum.ServiceRequest
            };
            var catalogItem = new ServiceCatalogItem
            {
                Id = 7,
                CategoryId = 2,
                SupportGroupId = 5,
                RequiresApproval = true,
                ApproverUserId = "approver-1",
                Approver = new ApplicationUser { Id = "approver-1", IsActive = true },
                SupportGroup = new SupportGroup { Id = 5, IsActive = true }
            };
            var sla = new SLASetting { ResponseTimeMinutes = 60, ResolutionTimeMinutes = 240 };
            Ticket? createdTicket = null;

            _currentUserService.Setup(x => x.Id).Returns("requester-1");
            _unitOfWork.Setup(x => x.SLASetting.GetByPriorityAsync((int)TicketPriority.Medium)).ReturnsAsync(sla);
            _unitOfWork.Setup(x => x.Ticket.CreateAsync(It.IsAny<Ticket>()))
                .Callback<Ticket>(ticket => createdTicket = ticket)
                .ReturnsAsync((Ticket ticket) => ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.ServiceCatalog.GetByIdAsync(7, false)).ReturnsAsync(catalogItem);
            _supportGroup.Setup(x => x.GetLeaderEmailsAsync(5)).ReturnsAsync(Array.Empty<string>());
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.CreateTicketAsync(request);

            createdTicket.Should().NotBeNull();
            createdTicket!.Type.Should().Be(TicketTypeEnum.ServiceRequest);
            createdTicket.ServiceCatalogItemId.Should().Be(7);
            createdTicket.CategoryId.Should().Be(2);
            createdTicket.SupportGroupId.Should().Be(5);
            createdTicket.Status.Should().Be(TicketStatus.Approval);
        }

        [Fact]
        public async Task CreateTicket_ServiceRequestWithoutApprovalStartsOpen()
        {
            var request = new CreateTicketDTO
            {
                Title = "Software installation",
                Description = "Install the approved application",
                Impact = TicketImpact.Low,
                Urgency = TicketUrgency.Low,
                ServiceCatalogItemId = 8,
                Type = TicketTypeEnum.ServiceRequest
            };
            var catalogItem = new ServiceCatalogItem
            {
                Id = 8,
                CategoryId = 2,
                SupportGroupId = 5,
                RequiresApproval = false,
                SupportGroup = new SupportGroup { Id = 5, IsActive = true }
            };
            Ticket? createdTicket = null;
            _unitOfWork.Setup(x => x.SLASetting.GetByPriorityAsync((int)TicketPriority.Low))
                .ReturnsAsync(new SLASetting { ResponseTimeMinutes = 60, ResolutionTimeMinutes = 240 });
            _unitOfWork.Setup(x => x.ServiceCatalog.GetByIdAsync(8, false)).ReturnsAsync(catalogItem);
            _unitOfWork.Setup(x => x.Ticket.CreateAsync(It.IsAny<Ticket>()))
                .Callback<Ticket>(ticket => createdTicket = ticket)
                .ReturnsAsync((Ticket ticket) => ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _supportGroup.Setup(x => x.GetLeaderEmailsAsync(5)).ReturnsAsync(Array.Empty<string>());
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.CreateTicketAsync(request);

            createdTicket.Should().NotBeNull();
            createdTicket!.Status.Should().Be(TicketStatus.Open);
            createdTicket.ServiceCatalogItemId.Should().Be(8);
        }

        #endregion

        #region UpdateTicket

        [Fact]
        public async Task UpdateTicket_WithWrongId_ThrowNotFoundException()
        {
            Ticket UpdateDTO = _fixture.Build<Ticket>()
                .With(t => t.Impact, TicketImpact.Low)
                .With(t => t.Urgency, TicketUrgency.Low)
                .Create();
            _unitOfWork.Setup(x =>  x.Ticket.GetTicketAsync(UpdateDTO.Id)).ReturnsAsync((TicketDTO)null);

            var act = async  () => await _ticketService.UpdateTicketAsync(UpdateDTO);
            await act.Should().ThrowAsync<TicketNotFoundException>();
        }

        [Fact]
        public async Task UpdateTicket_ValidData_UpdateTicket()
        {
            Ticket UpdateDTO = _fixture.Build<Ticket>()
                .With(t => t.CategoryId, 1)
                .With(t => t.Impact, TicketImpact.High)
                .With(t => t.Urgency, TicketUrgency.High)
                .Create();
            TicketDTO ticketDTO = _fixture.Build<TicketDTO>()
                .With(t => t.CategoryId, 1)
                .With(t => t.SupportGroupId, 2)
                .With(t => t.priority, TicketPriority.Low)
                .With(t => t.Impact, TicketImpact.Low)
                .With(t => t.Urgency, TicketUrgency.Low)
                .With(t => t.SLAResponseDeadline, DateTime.UtcNow.AddMinutes(10))
                .With(t => t.SLAResolutionDeadline, DateTime.UtcNow.AddMinutes(20))
                .Create();
            var sla = new SLASetting
            {
                Priority = TicketPriority.Critical,
                ResponseTimeMinutes = 30,
                ResolutionTimeMinutes = 240
            };
            Ticket? persistedTicket = null;

            _currentUserService.Setup(x => x.Id).Returns("userId");
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(UpdateDTO.Id)).ReturnsAsync(ticketDTO);
            _unitOfWork.Setup(x => x.SLASetting.GetByPriorityAsync((int)TicketPriority.Critical)).ReturnsAsync(sla);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.UpdateAsync(It.IsAny<Ticket>()))
                .Callback<Ticket>(ticket => persistedTicket = ticket)
                .Returns(Task.CompletedTask);

            await _ticketService.UpdateTicketAsync(UpdateDTO);

            persistedTicket.Should().NotBeNull();
            persistedTicket!.Priority.Should().Be(TicketPriority.Critical);
            persistedTicket.SupportGroupId.Should().Be(2);
            persistedTicket.SLAResponseBreached.Should().BeFalse();
            persistedTicket.SLAResolutionBreached.Should().BeFalse();
            persistedTicket.LastModifiedById.Should().Be("userId");
            _unitOfWork.Verify(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()), Times.Once);
            _unitOfWork.Verify(x => x.Ticket.UpdateAsync(It.IsAny<Ticket>()), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(), Times.Once);
        }

        [Fact]
        public async Task UpdateTicketAsync_TransferToCategoryDefaultGroup_AppendsAuditAndPreservesExistingHistory()
        {
            const int ticketId = 25;
            const string userId = "admin-1";
            var existingTicket = new TicketDTO
            {
                Id = ticketId,
                CategoryId = 1,
                SupportGroupId = 1,
                priority = TicketPriority.Critical,
                Impact = TicketImpact.High,
                Urgency = TicketUrgency.High,
                SLAResponseDeadline = DateTime.UtcNow.AddMinutes(30),
                SLAResolutionDeadline = DateTime.UtcNow.AddHours(4)
            };
            var transferRequest = new Ticket
            {
                Id = ticketId,
                CategoryId = 3,
                Impact = TicketImpact.High,
                Urgency = TicketUrgency.High
            };
            var previousAuditEntry = new TicketAuditLog
            {
                Id = 101,
                TicketId = ticketId,
                ChangeType = "Created",
                ChangedById = "reporter-1",
                ChangedDate = DateTime.UtcNow.AddDays(-1),
                NewValue = "Original ticket"
            };
            var auditHistory = new List<TicketAuditLog> { previousAuditEntry };
            TicketAuditLog? transferAuditEntry = null;

            _currentUserService.Setup(service => service.Id).Returns(userId);
            _unitOfWork.Setup(unitOfWork => unitOfWork.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(existingTicket);
            _unitOfWork.Setup(unitOfWork => unitOfWork.Category.GetByIdAsync(3))
                .ReturnsAsync(new Category
                {
                    Id = 3,
                    DefaultSupportGroupId = 2,
                    DefaultSupportGroup = new SupportGroup { Id = 2, IsActive = true }
                });
            _unitOfWork.Setup(unitOfWork => unitOfWork.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()))
                .Callback<TicketAuditLog>(entry =>
                {
                    transferAuditEntry = entry;
                    auditHistory.Add(entry);
                })
                .ReturnsAsync((TicketAuditLog entry) => entry);
            _unitOfWork.Setup(unitOfWork => unitOfWork.Ticket.UpdateAsync(It.IsAny<Ticket>())).Returns(Task.CompletedTask);
            _unitOfWork.Setup(unitOfWork => unitOfWork.CommitAsync()).ReturnsAsync(1);

            await _ticketService.UpdateTicketAsync(transferRequest);

            transferRequest.SupportGroupId.Should().Be(2);
            auditHistory.Should().HaveCount(2);
            auditHistory[0].Should().BeSameAs(previousAuditEntry);
            transferAuditEntry.Should().NotBeNull();
            transferAuditEntry!.ChangeType.Should().Be("Updated Ticket");
            transferAuditEntry.OldValue.Should().Contain("SupportGroupId: 1");
            transferAuditEntry.NewValue.Should().Contain("SupportGroupId: 2");
            _unitOfWork.Verify(unitOfWork => unitOfWork.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()), Times.Once);
            _unitOfWork.Verify(unitOfWork => unitOfWork.Ticket.UpdateAsync(transferRequest), Times.Once);
        }

        #endregion

        #region UpdateTicketStatus

        [Fact]
        public async Task UpdateTicketStatus_AdminCanChangeStatusOutsideRoleWorkflow()
        {
            var ticketId = 1;
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.status, TicketStatus.Open)
                .Create();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Admin);
            _currentUserService.Setup(x => x.Id).Returns("admin-1");
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.UpdateStatus(ticketId, TicketStatus.Closed, "admin-1")).Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.UpdateTicketStatus(ticketId, new TicketUpdateStatusDTO { NewStatus = (int)TicketStatus.Closed });

            _unitOfWork.Verify(x => x.Ticket.UpdateStatus(ticketId, TicketStatus.Closed, "admin-1"), Times.Once);
        }

        [Fact]
        public async Task UpdateTicketStatus_AdminCannotSetUndefinedStatus()
        {
            var ticketId = 1;
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.status, TicketStatus.Open)
                .Create();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Admin);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);

            var act = async () => await _ticketService.UpdateTicketStatus(
                ticketId,
                new TicketUpdateStatusDTO { NewStatus = 0 });

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
            _unitOfWork.Verify(x => x.Ticket.UpdateStatus(It.IsAny<int>(), It.IsAny<TicketStatus>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UpdateTicketStatus_AdminCanApproveServiceRequest()
        {
            const int ticketId = 1;
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.Type, TicketTypeEnum.ServiceRequest)
                .With(t => t.status, TicketStatus.Approval)
                .Create();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Admin);
            _currentUserService.Setup(x => x.Id).Returns("admin-1");
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.UpdateStatus(ticketId, TicketStatus.Open, "admin-1")).Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.UpdateTicketStatus(ticketId, new TicketUpdateStatusDTO { NewStatus = (int)TicketStatus.Open });

            _unitOfWork.Verify(x => x.Ticket.UpdateStatus(ticketId, TicketStatus.Open, "admin-1"), Times.Once);
        }

        [Fact]
        public async Task UpdateTicketStatus_IncidentCannotUseServiceRequestApprovalTransition()
        {
            const int ticketId = 1;
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.Type, TicketTypeEnum.Incident)
                .With(t => t.status, TicketStatus.Open)
                .Create();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.User);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);

            var act = async () => await _ticketService.UpdateTicketStatus(
                ticketId,
                new TicketUpdateStatusDTO { NewStatus = (int)TicketStatus.Approval });

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
            _unitOfWork.Verify(x => x.Ticket.UpdateStatus(It.IsAny<int>(), It.IsAny<TicketStatus>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task UpdateTicketStatus_AdminRejectingServiceRequestNotifiesRequester()
        {
            const int ticketId = 1;
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.Type, TicketTypeEnum.ServiceRequest)
                .With(t => t.status, TicketStatus.Approval)
                .Create();
            var emails = new TicketUsersEmails { ReporterEmail = "requester@example.com" };

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Admin);
            _currentUserService.Setup(x => x.Id).Returns("admin-1");
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.UpdateStatus(ticketId, TicketStatus.Canceled, "admin-1")).Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.Ticket.GetTicketUsersEmailsAsync(ticketId)).ReturnsAsync(emails);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.UpdateTicketStatus(ticketId, new TicketUpdateStatusDTO { NewStatus = (int)TicketStatus.Canceled });

            _backgroundJob.Verify(x => x.EnqueueEmail(
                "requester@example.com",
                "Ticket Canceled",
                It.Is<string>(message => message.Contains(ticketId.ToString()))), Times.Once);
        }

        #endregion

        #region AssignTechnician

        [Fact]
        public async Task AssignTechnician_WithMissingTicket_ThrowsTicketNotFoundException()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-1";

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync((TicketDTO)null);

            var act = async () => await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            await act.Should().ThrowAsync<TicketNotFoundException>();
        }

        [Fact]
        public async Task AssignTechnician_TechnicianAssignsOther_ThrowsBusinessRuleViolationException()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-2";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .Create();

            _currentUserService.Setup(x => x.Id).Returns("tech-1");
            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Agent);
            _supportGroup.Setup(x => x.GetResponsibilityAsync("tech-1", 1)).ReturnsAsync(SupportGroupResponsibility.Technician);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);

            var act = async () => await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
        }

        [Fact]
        public async Task AssignTechnician_WithMissingTechnician_ThrowsNotFoundException()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-1";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .Create();

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _identityService.Setup(x => x.FindByIdAsync(newTechnicianId)).ReturnsAsync((ApplicationUser)null);

            var act = async () => await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            await act.Should().ThrowAsync<NotFoundException>();
            _identityService.Verify(x => x.FindByIdAsync(newTechnicianId), Times.Once);
            _unitOfWork.Verify(x => x.Ticket.GetTicketAsync(ticketId), Times.Once);
        }

        [Fact]
        public async Task AssignTechnician_RejectsTechnicianOutsideTicketGroup()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-2";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .Create();
            var technician = new ApplicationUser { DepartmentId = 2, FullName = "Tech User" };

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _identityService.Setup(x => x.FindByIdAsync(newTechnicianId)).ReturnsAsync(technician);
            _identityService.Setup(x => x.GetUserRolesAsync(technician)).ReturnsAsync(new List<string> { nameof(RoleEnum.Agent) });
            _currentUserService.Setup(x => x.Id).Returns("leader-1");
            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Agent);
            _supportGroup.Setup(x => x.GetResponsibilityAsync("leader-1", 1)).ReturnsAsync(SupportGroupResponsibility.Leader);
            _supportGroup.Setup(x => x.IsMemberAsync(newTechnicianId, 1)).ReturnsAsync(false);

            var act = async () => await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            await act.Should().ThrowAsync<BusinessRuleViolationException>();
            _unitOfWork.Verify(x => x.Ticket.AssignTechnician(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task AssignTechnician_AdminCanAssignTechnicianFromAnotherDepartment()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-2";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .With(t => t.AssignedToFullname, (string?)null)
                .Create();
            var technician = new ApplicationUser { Id = newTechnicianId, DepartmentId = 2, FullName = "Tech User" };

            _currentUserService.Setup(x => x.Id).Returns("admin-1");
            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Admin);
            _currentUserService.Setup(x => x.DeptId).Returns(1);
            _supportGroup.Setup(x => x.IsMemberAsync(newTechnicianId, 1)).ReturnsAsync(true);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _identityService.Setup(x => x.FindByIdAsync(newTechnicianId)).ReturnsAsync(technician);
            _identityService.Setup(x => x.GetUserRolesAsync(technician)).ReturnsAsync(new List<string> { nameof(RoleEnum.Agent) });
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.AssignTechnician(ticketId, newTechnicianId, "admin-1")).Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            _unitOfWork.Verify(x => x.Ticket.AssignTechnician(ticketId, newTechnicianId, "admin-1"), Times.Once);
        }

        [Fact]
        public async Task AssignTechnician_GroupLeaderCanAssignAnotherGroupAgent()
        {
            const int ticketId = 1;
            const string leaderId = "leader-1";
            const string assignedAgentId = "agent-2";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .With(t => t.AssignedToFullname, (string?)null)
                .Create();
            var assignedAgent = new ApplicationUser { Id = assignedAgentId, FullName = "Assigned Agent" };

            _currentUserService.Setup(x => x.Id).Returns(leaderId);
            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Agent);
            _supportGroup.Setup(x => x.GetResponsibilityAsync(leaderId, 1)).ReturnsAsync(SupportGroupResponsibility.Leader);
            _supportGroup.Setup(x => x.IsMemberAsync(assignedAgentId, 1)).ReturnsAsync(true);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _identityService.Setup(x => x.FindByIdAsync(assignedAgentId)).ReturnsAsync(assignedAgent);
            _identityService.Setup(x => x.GetUserRolesAsync(assignedAgent)).ReturnsAsync(new List<string> { nameof(RoleEnum.Agent) });
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.AssignTechnician(ticketId, assignedAgentId, leaderId)).Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.AssignTechnician(ticketId, assignedAgentId);

            _unitOfWork.Verify(x => x.Ticket.AssignTechnician(ticketId, assignedAgentId, leaderId), Times.Once);
        }

        [Fact]
        public async Task AssignTechnician_TechnicianSelfAssignsUnassignedGroupTicket()
        {
            var ticketId = 1;
            var newTechnicianId = "tech-1";
            var ticket = _fixture.Build<TicketDTO>()
                .With(t => t.SupportGroupId, 1)
                .With(t => t.AssignedToId, (string?)null)
                .With(t => t.AssignedToFullname, (string?)null)
                .Create();
            var technician = new ApplicationUser { Id = newTechnicianId, DepartmentId = 1, FullName = "Tech User" };

            _currentUserService.Setup(x => x.Id).Returns("tech-1");
            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Agent);
            _currentUserService.Setup(x => x.DeptId).Returns(1);
            _supportGroup.Setup(x => x.GetResponsibilityAsync("tech-1", 1)).ReturnsAsync(SupportGroupResponsibility.Technician);
            _supportGroup.Setup(x => x.IsMemberAsync(newTechnicianId, 1)).ReturnsAsync(true);

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _identityService.Setup(x => x.FindByIdAsync(newTechnicianId)).ReturnsAsync(technician);
            _identityService.Setup(x => x.GetUserRolesAsync(technician)).ReturnsAsync(new List<string> { nameof(RoleEnum.Agent) });
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.AssignTechnician(ticketId, newTechnicianId, "tech-1")).Returns(Task.CompletedTask);

            var act = async () => await _ticketService.AssignTechnician(ticketId, newTechnicianId);

            await act.Should().NotThrowAsync();
            ticket.AssignedToId.Should().BeNull();
            _unitOfWork.Verify(x => x.TicketAuditLog.CreateAsync(It.Is<TicketAuditLog>(log => log.OldValue == "Unassigned" && log.NewValue == technician.FullName)), Times.Once);
            _unitOfWork.Verify(x => x.Ticket.AssignTechnician(ticketId, "tech-1", "tech-1"), Times.Once);
        }

        #endregion

        #region GetTicketById

        [Fact]
        public async Task GetTicketByIdAsync_WithValidId_ReturnsTicket()
        {
            var ticketId = 10;
            var expected = _fixture.Create<TicketFullResponseDTO>();

            _unitOfWork.Setup(x => x.Ticket.GetFullTicketAsync(ticketId)).ReturnsAsync(expected);

            var result = await _ticketService.GetTicketByIdAsync(ticketId);

            result.Should().BeEquivalentTo(expected);
            _unitOfWork.Verify(x => x.Ticket.GetFullTicketAsync(ticketId), Times.Once);
        }

        #endregion

        #region DeleteTicket

        [Fact]
        public async Task DeleteTicket_WithMissingTicket_ThrowsTicketNotFoundException()
        {
            var ticketId = 5;
            var userId = "user-1";

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync((TicketDTO)null);
            _currentUserService.Setup(x => x.Id).Returns(userId);

            var act = async () => await _ticketService.DeleteTicket(ticketId);

            await act.Should().ThrowAsync<TicketNotFoundException>();
        }

        [Fact]
        public async Task DeleteTicket_WithValidTicket_CreatesAuditLogAndDeletes()
        {
            var ticketId = 5;
            var userId = "user-1";
            var ticket = _fixture.Create<TicketDTO>();

            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(ticket);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>())).ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.DeleteAsync(ticketId)).Returns(Task.CompletedTask);
            _currentUserService.Setup(x => x.Id).Returns(userId);

            var act = async () => await _ticketService.DeleteTicket(ticketId);

            await act.Should().NotThrowAsync();
            _unitOfWork.Verify(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()), Times.Once);
            _unitOfWork.Verify(x => x.Ticket.DeleteAsync(ticketId), Times.Once);
        }

        #endregion

        #region GetAllTickets

        [Fact]
        public async Task GetAllTicketsAsync_AgentRole_FiltersBySupportGroupMembership()
        {
            var queryParams = new TicketQueryParams();
            TicketQueryParams? captured = null;
            var expected = new List<TicketResponseDTO>();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.Agent);
            _currentUserService.Setup(x => x.DeptId).Returns(3);
            _currentUserService.Setup(x => x.Id).Returns("agent");
            _supportGroup.Setup(x => x.GetGroupIdsForUserAsync("agent"))
                .ReturnsAsync(new[] { 1, 2 });

            _unitOfWork.Setup(x => x.Ticket.GetAllAsync(It.IsAny<TicketQueryParams>()))
                .Callback<TicketQueryParams>(p => captured = p)
                .ReturnsAsync(expected);

            var result = await _ticketService.GetAllTicketsAsync(queryParams);

            result.Should().BeEquivalentTo(expected);
            captured.Should().NotBeNull();
            captured!.AgentUserId.Should().Be("agent");
            captured.AgentSupportGroupIds.Should().BeEquivalentTo(new[] { 1, 2 });
            captured.ReporterId.Should().BeNull();
        }

        [Fact]
        public async Task GetAllTicketsAsync_UserRole_FiltersByReporter()
        {
            var queryParams = new TicketQueryParams();
            TicketQueryParams? captured = null;
            var expected = new List<TicketResponseDTO>();

            _currentUserService.Setup(x => x.Role).Returns(RoleEnum.User);
            _currentUserService.Setup(x => x.DeptId).Returns(2);
            _currentUserService.Setup(x => x.Id).Returns("user-1");

            _unitOfWork.Setup(x => x.Ticket.GetAllAsync(It.IsAny<TicketQueryParams>()))
                .Callback<TicketQueryParams>(p => captured = p)
                .ReturnsAsync(expected);

            var result = await _ticketService.GetAllTicketsAsync(queryParams);

            result.Should().BeEquivalentTo(expected);
            captured.Should().NotBeNull();
            captured!.ReporterId.Should().Be("user-1");
            captured.DepartmentId.Should().BeNull();
        }

        #endregion

        #region UpdateTicketImpactUrgency

        [Fact]
        public async Task UpdateTicketImpactUrgency_RecalculatesPriorityAndRefreshesSla()
        {
            const int ticketId = 7;
            const string userId = "manager-1";
            var currentTicket = _fixture.Build<TicketDTO>()
                .With(t => t.Id, ticketId)
                .With(t => t.priority, TicketPriority.Low)
                .With(t => t.Impact, TicketImpact.Low)
                .With(t => t.Urgency, TicketUrgency.Low)
                .With(t => t.SLAResponseDeadline, DateTime.UtcNow.AddMinutes(10))
                .With(t => t.SLAResolutionDeadline, DateTime.UtcNow.AddMinutes(20))
                .With(t => t.SLAResponseBreached, true)
                .With(t => t.SLAResolutionBreached, true)
                .Create();
            var sla = new SLASetting
            {
                Priority = TicketPriority.High,
                ResponseTimeMinutes = 120,
                ResolutionTimeMinutes = 480
            };
            Ticket? updatedTicket = null;

            _currentUserService.Setup(x => x.Id).Returns(userId);
            _unitOfWork.Setup(x => x.Ticket.GetTicketAsync(ticketId)).ReturnsAsync(currentTicket);
            _unitOfWork.Setup(x => x.SLASetting.GetByPriorityAsync((int)TicketPriority.High)).ReturnsAsync(sla);
            _unitOfWork.Setup(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()))
                .ReturnsAsync(new TicketAuditLog());
            _unitOfWork.Setup(x => x.Ticket.UpdateImpactUrgencyAsync(It.IsAny<Ticket>()))
                .Callback<Ticket>(ticket => updatedTicket = ticket)
                .Returns(Task.CompletedTask);
            _unitOfWork.Setup(x => x.CommitAsync()).ReturnsAsync(1);

            await _ticketService.UpdateTicketImpactUrgencyAsync(ticketId, new TicketImpactUrgencyUpdateDTO
            {
                Impact = TicketImpact.Medium,
                Urgency = TicketUrgency.High
            });

            updatedTicket.Should().NotBeNull();
            updatedTicket!.Priority.Should().Be(TicketPriority.High);
            updatedTicket.Impact.Should().Be(TicketImpact.Medium);
            updatedTicket.Urgency.Should().Be(TicketUrgency.High);
            updatedTicket.SLAResponseBreached.Should().BeFalse();
            updatedTicket.SLAResolutionBreached.Should().BeFalse();
            updatedTicket.SLAResponseDeadline.Should().BeAfter(DateTime.UtcNow);
            updatedTicket.SLAResolutionDeadline.Should().BeAfter(updatedTicket.SLAResponseDeadline);
            _unitOfWork.Verify(x => x.TicketAuditLog.CreateAsync(It.IsAny<TicketAuditLog>()), Times.Once);
            _unitOfWork.Verify(x => x.Ticket.UpdateImpactUrgencyAsync(It.IsAny<Ticket>()), Times.Once);
            _unitOfWork.Verify(x => x.CommitAsync(), Times.Once);
        }

        #endregion
    }
}
