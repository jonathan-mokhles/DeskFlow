using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.SupportGroupDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Core.Exceptions;
using DeskFlow.Core.ServicesContracts;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Core.Services
{
    public class SupportGroupService : ISupportGroupService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IIdentityService _identityService;

        public SupportGroupService(IUnitOfWork unitOfWork, IIdentityService identityService)
        {
            _unitOfWork = unitOfWork;
            _identityService = identityService;
        }

        public async Task<IReadOnlyCollection<SupportGroupResponseDTO>> GetAllAsync()
        {
            var groups = await _unitOfWork.SupportGroup.GetAllAsync();
            return groups.Select(group => new SupportGroupResponseDTO
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                IsActive = group.IsActive
            }).ToArray();
        }

        public async Task<IReadOnlyCollection<SupportGroupMemberResponseDTO>> GetMembersAsync(int supportGroupId)
        {
            await GetGroupOrThrowAsync(supportGroupId);
            var members = await _unitOfWork.SupportGroup.GetMembersAsync(supportGroupId);
            return members.Select(member => new SupportGroupMemberResponseDTO
            {
                UserId = member.UserId,
                FullName = member.User.FullName,
                Email = member.User.Email ?? string.Empty,
                Responsibility = member.Responsibility
            }).ToArray();
        }

        public async Task SetMemberAsync(int supportGroupId, string userId, SetSupportGroupMemberDTO request)
        {
            var group = await GetGroupOrThrowAsync(supportGroupId);
            if (!group.IsActive)
            {
                throw new ValidationException("Members cannot be added to an inactive support group.");
            }
            if (!Enum.IsDefined(request.Responsibility))
            {
                throw new ValidationException($"Invalid support group responsibility: {request.Responsibility}.");
            }

            var user = await _identityService.FindByIdAsync(userId);
            if (user == null)
            {
                throw new NotFoundException("User not found.");
            }
            if (!user.IsActive)
            {
                throw new ValidationException("Inactive users cannot be added to a support group.");
            }

            var roles = await _identityService.GetUserRolesAsync(user);
            if (!roles.Contains(nameof(RoleEnum.Agent), StringComparer.OrdinalIgnoreCase))
            {
                throw new ValidationException("Only Agents can be added to support groups.");
            }

            await _unitOfWork.SupportGroup.SaveMemberAsync(new SupportGroupMember
            {
                UserId = userId,
                SupportGroupId = supportGroupId,
                Responsibility = request.Responsibility
            });
            await _unitOfWork.CommitAsync();
        }

        public async Task RemoveMemberAsync(int supportGroupId, string userId)
        {
            await GetGroupOrThrowAsync(supportGroupId);
            if (!await _unitOfWork.SupportGroup.RemoveMemberAsync(userId, supportGroupId))
            {
                throw new NotFoundException("Support group membership not found.");
            }

            await _unitOfWork.CommitAsync();
        }

        private async Task<SupportGroup> GetGroupOrThrowAsync(int supportGroupId)
        {
            return await _unitOfWork.SupportGroup.GetByIdAsync(supportGroupId)
                ?? throw new NotFoundException("Support group not found.");
        }
    }
}
