using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.DTOs.shared;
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
        private readonly ICurrentUserService _currentUser;

        public SupportGroupService(IUnitOfWork unitOfWork, IIdentityService identityService, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _identityService = identityService;
            _currentUser = currentUser;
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

        public async Task<SupportGroupResponseDTO> GetByIdAsync(int supportGroupId)
        {
            var group = await GetGroupOrThrowAsync(supportGroupId);
            return ToResponseDto(group);
        }

        public async Task<int> CreateAsync(CreateSupportGroupDTO request)
        {
            await ValidateNameAsync(request.Name);

            var group = new SupportGroup
            {
                Name = request.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                IsActive = true
            };

            await _unitOfWork.SupportGroup.CreateAsync(group);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SupportGroup",
                Action = "Created",
                NewValue = $"Name: {group.Name}, Description: {group.Description}, IsActive: {group.IsActive}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
            return group.Id;
        }

        public async Task UpdateAsync(int supportGroupId, UpdateSupportGroupDTO request)
        {
            var group = await GetGroupOrThrowAsync(supportGroupId);
            await ValidateNameAsync(request.Name, supportGroupId);
            var oldName = group.Name;
            var oldDescription = group.Description;
            var oldIsActive = group.IsActive;

            group.Name = request.Name.Trim();
            group.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            group.IsActive = request.IsActive;

            await _unitOfWork.SupportGroup.UpdateAsync(group);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SupportGroup",
                EntityId = group.Id.ToString(),
                Action = "Updated",
                OldValue = $"Name: {oldName}, Description: {oldDescription}, IsActive: {oldIsActive}",
                NewValue = $"Name: {group.Name}, Description: {group.Description}, IsActive: {group.IsActive}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
        }

        public async Task DeleteAsync(int supportGroupId)
        {
            var group = await GetGroupOrThrowAsync(supportGroupId);
            if (!await _unitOfWork.SupportGroup.DeactivateAsync(supportGroupId))
            {
                throw new NotFoundException("Support group not found.");
            }

            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SupportGroup",
                EntityId = supportGroupId.ToString(),
                Action = "Deactivated",
                OldValue = $"Name: {group.Name}, IsActive: true",
                NewValue = $"Name: {group.Name}, IsActive: false",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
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
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SupportGroupMembership",
                EntityId = $"{supportGroupId}/{userId}",
                Action = "Set",
                NewValue = $"User: {user.FullName}, Responsibility: {request.Responsibility}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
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

            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SupportGroupMembership",
                EntityId = $"{supportGroupId}/{userId}",
                Action = "Removed",
                OldValue = $"SupportGroupId: {supportGroupId}",
                NewValue = $"UserId: {userId}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
        }

        private async Task<SupportGroup> GetGroupOrThrowAsync(int supportGroupId)
        {
            return await _unitOfWork.SupportGroup.GetByIdAsync(supportGroupId)
                ?? throw new NotFoundException("Support group not found.");
        }

        private async Task ValidateNameAsync(string name, int? excludedSupportGroupId = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ValidationException("Support group name is required.");
            }

            var groups = await _unitOfWork.SupportGroup.GetAllAsync();
            if (groups.Any(group =>
                (!excludedSupportGroupId.HasValue || group.Id != excludedSupportGroupId.Value) &&
                string.Equals(group.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                throw new ValidationException("A support group with this name already exists.");
            }
        }

        private static SupportGroupResponseDTO ToResponseDto(SupportGroup group)
        {
            return new SupportGroupResponseDTO
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                IsActive = group.IsActive
            };
        }
    }
}
