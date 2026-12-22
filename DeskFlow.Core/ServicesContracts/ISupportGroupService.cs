using DeskFlow.Core.DTOs.SupportGroupDTOs;

namespace DeskFlow.Core.ServicesContracts
{
    public interface ISupportGroupService
    {
        Task<IReadOnlyCollection<SupportGroupResponseDTO>> GetAllAsync();
        Task<SupportGroupResponseDTO> GetByIdAsync(int supportGroupId);
        Task<int> CreateAsync(CreateSupportGroupDTO request);
        Task UpdateAsync(int supportGroupId, UpdateSupportGroupDTO request);
        Task DeleteAsync(int supportGroupId);
        Task<IReadOnlyCollection<SupportGroupMemberResponseDTO>> GetMembersAsync(int supportGroupId);
        Task SetMemberAsync(int supportGroupId, string userId, SetSupportGroupMemberDTO request);
        Task RemoveMemberAsync(int supportGroupId, string userId);
    }
}
