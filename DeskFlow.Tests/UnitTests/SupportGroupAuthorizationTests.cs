using DeskFlow.Core.Authorization.Handlers;
using DeskFlow.Core.Authorization.Requirements;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Moq;
using System.Security.Claims;

namespace DeskFlow.Tests.UnitTests
{
    public class SupportGroupAuthorizationTests
    {
        [Fact]
        public async Task Technician_CannotAccessTicketFromUnrelatedGroup()
        {
            const string technicianId = "technician-1";
            const int unrelatedGroupId = 2;
            var tickets = new Mock<ITicketRepository>();
            var groups = new Mock<ISupportGroupRepository>();
            tickets.Setup(repository => repository.GetTicketAsync(42))
                .ReturnsAsync(new TicketDTO
                {
                    Id = 42,
                    SupportGroupId = unrelatedGroupId,
                    AssignedToId = technicianId,
                    ReportedById = "reporter-1"
                });
            groups.Setup(repository => repository.IsMemberAsync(technicianId, unrelatedGroupId)).ReturnsAsync(false);
            var handler = new TicketParticipantHandler(tickets.Object, groups.Object);
            var context = CreateContext(new TicketParticipantRequirement(), technicianId, 42);

            await handler.HandleAsync(context);

            context.HasSucceeded.Should().BeFalse();
            groups.Verify(repository => repository.IsMemberAsync(technicianId, unrelatedGroupId), Times.Once);
        }

        [Fact]
        public async Task GroupLeader_CannotManageTicketOwnedByAnotherGroup()
        {
            const string leaderId = "leader-1";
            const int otherGroupId = 2;
            var tickets = new Mock<ITicketRepository>();
            var groups = new Mock<ISupportGroupRepository>();
            tickets.Setup(repository => repository.GetTicketAsync(42))
                .ReturnsAsync(new TicketDTO { Id = 42, SupportGroupId = otherGroupId });
            groups.Setup(repository => repository.IsMemberAsync(leaderId, otherGroupId)).ReturnsAsync(false);
            var handler = new AdminOrAgentHandler(tickets.Object, groups.Object);
            var context = CreateContext(new AdminOrAgentRequirement(), leaderId, 42);

            await handler.HandleAsync(context);

            context.HasSucceeded.Should().BeFalse();
            groups.Verify(repository => repository.IsMemberAsync(leaderId, otherGroupId), Times.Once);
        }

        private static AuthorizationHandlerContext CreateContext(IAuthorizationRequirement requirement, string userId, int ticketId)
        {
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, nameof(RoleEnum.Agent))
            }, "Test");
            return new AuthorizationHandlerContext(new[] { requirement }, new ClaimsPrincipal(identity), ticketId);
        }
    }
}
