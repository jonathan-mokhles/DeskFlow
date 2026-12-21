using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.DTOs.TicketDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Infrastructure.DbContext;
using DeskFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Tests.UnitTests
{
    public class TicketRepositorySupportGroupTests
    {
        [Fact]
        public async Task GetAllAsync_AgentReceivesMemberGroupTicketsAndTheirAssignmentsButNotOtherGroups()
        {
            await using var db = CreateContext();
            await db.Database.EnsureCreatedAsync();
            const string agentId = "agent-1";
            var department = await db.Departments.FirstAsync(department => department.Id == 1);
            var category = await db.Categories.FirstAsync(category => category.Id == 1);
            var group1 = await db.SupportGroups.FirstAsync(group => group.Id == 1);
            var group2 = await db.SupportGroups.FirstAsync(group => group.Id == 2);
            var group3 = await db.SupportGroups.FirstAsync(group => group.Id == 3);
            var reporter = new ApplicationUser { Id = "reporter-1", FullName = "Reporter", DepartmentId = department.Id, Department = department };
            db.Users.AddRange(reporter, new ApplicationUser { Id = agentId, FullName = "Agent", DepartmentId = department.Id, Department = department });
            db.Tickets.AddRange(
                CreateTicket(1, group1, reporter, category),
                CreateTicket(2, group2, reporter, category),
                CreateTicket(3, group3, reporter, category),
                CreateTicket(4, group3, reporter, category, agentId));
            await db.SaveChangesAsync();
            Assert.Equal(4, await db.Tickets.CountAsync());
            var repository = new TicketRepository(db);
            var unfiltered = await repository.GetAllAsync(new TicketQueryParams());
            Assert.Equal(4, unfiltered.Count());
            var query = new TicketQueryParams
            {
                AgentUserId = agentId,
                AgentSupportGroupIds = new[] { 1, 2 }
            };

            var results = await repository.GetAllAsync(query);

            Assert.Equal(new[] { 1, 2 }, results.Select(ticket => ticket.Id).OrderBy(id => id));
            Assert.DoesNotContain(results, ticket => ticket.Id == 3);
            Assert.DoesNotContain(results, ticket => ticket.Id == 4);
        }

        private static Ticket CreateTicket(int id, SupportGroup supportGroup, ApplicationUser reporter, Category category, string? assignedToId = null)
        {
            return new Ticket
            {
                Id = id,
                Title = $"Ticket {id}",
                Description = "Ticket details",
                Impact = TicketImpact.Low,
                Urgency = TicketUrgency.Low,
                Priority = TicketPriority.Low,
                Status = TicketStatus.Open,
                Type = TicketTypeEnum.Incident,
                CategoryId = category.Id,
                Category = category,
                SupportGroupId = supportGroup.Id,
                SupportGroup = supportGroup,
                ReportedById = reporter.Id,
                ReportedBy = reporter,
                LastModifiedById = reporter.Id,
                LastModifiedBy = reporter,
                AssignedToId = assignedToId,
                CreatedDate = DateTime.UtcNow,
                LastModifiedDate = DateTime.UtcNow,
                SLAResponseDeadline = DateTime.UtcNow.AddHours(1),
                SLAResolutionDeadline = DateTime.UtcNow.AddHours(2)
            };
        }

        private static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"ticket-groups-{Guid.NewGuid()}")
                .Options;
            return new ApplicationDbContext(options);
        }
    }
}
