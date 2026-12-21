using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Enums;
using DeskFlow.Infrastructure.DbContext;
using DeskFlow.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Tests.UnitTests
{
    public class SupportGroupRepositoryTests
    {
        [Fact]
        public async Task SaveMemberAsync_AllowsTechnicianToBelongToMultipleGroups()
        {
            await using var db = CreateContext();
            db.Users.Add(new ApplicationUser { Id = "agent-multiple", FullName = "Multi-group Agent" });
            await db.SaveChangesAsync();
            var repository = new SupportGroupRepository(db);

            await repository.SaveMemberAsync(new SupportGroupMember
            {
                UserId = "agent-multiple",
                SupportGroupId = 1,
                Responsibility = SupportGroupResponsibility.Technician
            });
            await repository.SaveMemberAsync(new SupportGroupMember
            {
                UserId = "agent-multiple",
                SupportGroupId = 2,
                Responsibility = SupportGroupResponsibility.Technician
            });
            await db.SaveChangesAsync();

            var memberships = await db.SupportGroupMembers
                .Where(member => member.UserId == "agent-multiple")
                .OrderBy(member => member.SupportGroupId)
                .ToListAsync();

            Assert.Equal(new[] { 1, 2 }, memberships.Select(member => member.SupportGroupId));
            Assert.All(memberships, member => Assert.Equal(SupportGroupResponsibility.Technician, member.Responsibility));
        }

        [Fact]
        public async Task SaveMemberAsync_StoresDifferentResponsibilityPerGroup()
        {
            await using var db = CreateContext();
            db.Users.Add(new ApplicationUser { Id = "agent-mixed", FullName = "Mixed-responsibility Agent" });
            await db.SaveChangesAsync();
            var repository = new SupportGroupRepository(db);

            await repository.SaveMemberAsync(new SupportGroupMember
            {
                UserId = "agent-mixed",
                SupportGroupId = 1,
                Responsibility = SupportGroupResponsibility.Leader
            });
            await repository.SaveMemberAsync(new SupportGroupMember
            {
                UserId = "agent-mixed",
                SupportGroupId = 2,
                Responsibility = SupportGroupResponsibility.Technician
            });
            await db.SaveChangesAsync();

            var responsibilities = await db.SupportGroupMembers
                .Where(member => member.UserId == "agent-mixed")
                .ToDictionaryAsync(member => member.SupportGroupId, member => member.Responsibility);

            Assert.Equal(SupportGroupResponsibility.Leader, responsibilities[1]);
            Assert.Equal(SupportGroupResponsibility.Technician, responsibilities[2]);
        }

        private static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"support-groups-{Guid.NewGuid()}")
                .Options;
            return new ApplicationDbContext(options);
        }
    }
}
