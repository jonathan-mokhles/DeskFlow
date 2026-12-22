using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Enums;

namespace DeskFlow.Core.Domain.RepositoriesContracts
{
    public interface ISupportGroupRepository
    {
        Task<IReadOnlyCollection<SupportGroup>> GetAllAsync();
        Task<SupportGroup?> GetByIdAsync(int supportGroupId);
        Task<SupportGroup> CreateAsync(SupportGroup supportGroup);
        Task UpdateAsync(SupportGroup supportGroup);
        Task<bool> DeactivateAsync(int supportGroupId);
        Task<IReadOnlyCollection<SupportGroupMember>> GetMembersAsync(int supportGroupId);
        Task SaveMemberAsync(SupportGroupMember member);
        Task<bool> RemoveMemberAsync(string userId, int supportGroupId);
        Task<IReadOnlyCollection<int>> GetGroupIdsForUserAsync(string userId);
        Task<bool> IsMemberAsync(string userId, int supportGroupId);
        Task<SupportGroupResponsibility?> GetResponsibilityAsync(string userId, int supportGroupId);
        Task<IReadOnlyCollection<string>> GetLeaderEmailsAsync(int supportGroupId);
    }
}
