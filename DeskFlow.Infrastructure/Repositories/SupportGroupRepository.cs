using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Enums;
using DeskFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Repositories
{
    public class SupportGroupRepository : ISupportGroupRepository
    {
        private readonly ApplicationDbContext _db;

        public SupportGroupRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyCollection<SupportGroup>> GetAllAsync()
        {
            return await _db.SupportGroups
                .OrderBy(group => group.Name)
                .ToListAsync();
        }

        public Task<SupportGroup?> GetByIdAsync(int supportGroupId)
        {
            return _db.SupportGroups.FirstOrDefaultAsync(group => group.Id == supportGroupId);
        }

        public async Task<SupportGroup> CreateAsync(SupportGroup supportGroup)
        {
            await _db.SupportGroups.AddAsync(supportGroup);
            return supportGroup;
        }

        public Task UpdateAsync(SupportGroup supportGroup)
        {
            _db.SupportGroups.Update(supportGroup);
            return Task.CompletedTask;
        }

        public async Task<bool> DeactivateAsync(int supportGroupId)
        {
            var supportGroup = await _db.SupportGroups.FindAsync(supportGroupId);
            if (supportGroup == null)
            {
                return false;
            }

            supportGroup.IsActive = false;
            return true;
        }

        public async Task<IReadOnlyCollection<SupportGroupMember>> GetMembersAsync(int supportGroupId)
        {
            return await _db.SupportGroupMembers
                .Include(member => member.User)
                .Where(member => member.SupportGroupId == supportGroupId)
                .OrderBy(member => member.User.FullName)
                .ToListAsync();
        }

        public async Task SaveMemberAsync(SupportGroupMember member)
        {
            var existing = await _db.SupportGroupMembers.FindAsync(member.UserId, member.SupportGroupId);
            if (existing == null)
            {
                await _db.SupportGroupMembers.AddAsync(member);
                return;
            }

            existing.Responsibility = member.Responsibility;
        }

        public async Task<bool> RemoveMemberAsync(string userId, int supportGroupId)
        {
            var member = await _db.SupportGroupMembers.FindAsync(userId, supportGroupId);
            if (member == null)
            {
                return false;
            }

            _db.SupportGroupMembers.Remove(member);
            return true;
        }

        public async Task<IReadOnlyCollection<int>> GetGroupIdsForUserAsync(string userId)
        {
            return await _db.SupportGroupMembers
                .Where(member => member.UserId == userId && member.SupportGroup.IsActive)
                .Select(member => member.SupportGroupId)
                .ToListAsync();
        }

        public Task<bool> IsMemberAsync(string userId, int supportGroupId)
        {
            return _db.SupportGroupMembers.AnyAsync(member =>
                member.UserId == userId &&
                member.SupportGroupId == supportGroupId &&
                member.SupportGroup.IsActive);
        }

        public Task<SupportGroupResponsibility?> GetResponsibilityAsync(string userId, int supportGroupId)
        {
            return _db.SupportGroupMembers
                .Where(member => member.UserId == userId && member.SupportGroupId == supportGroupId && member.SupportGroup.IsActive)
                .Select(member => (SupportGroupResponsibility?)member.Responsibility)
                .FirstOrDefaultAsync();
        }

        public async Task<IReadOnlyCollection<string>> GetLeaderEmailsAsync(int supportGroupId)
        {
            return await _db.SupportGroupMembers
                .Where(member => member.SupportGroupId == supportGroupId &&
                                 member.Responsibility == SupportGroupResponsibility.Leader &&
                                 member.SupportGroup.IsActive &&
                                 member.User.Email != null)
                .Select(member => member.User.Email!)
                .ToListAsync();
        }
    }
}
