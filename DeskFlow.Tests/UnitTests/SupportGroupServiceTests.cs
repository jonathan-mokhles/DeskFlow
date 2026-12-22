using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.DTOs.shared;
using DeskFlow.Core.DTOs.SupportGroupDTOs;
using DeskFlow.Core.Enums;
using DeskFlow.Core.Services;
using DeskFlow.Core.ServicesContracts;
using FluentAssertions;
using Moq;
using System.ComponentModel.DataAnnotations;

namespace DeskFlow.Tests.UnitTests
{
    public class SupportGroupServiceTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly Mock<ISupportGroupRepository> _supportGroups = new();
        private readonly Mock<IIdentityService> _identityService = new();
        private readonly Mock<ISystemAuditLogRepository> _systemAuditLog = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly ISupportGroupService _service;

        public SupportGroupServiceTests()
        {
            _unitOfWork.SetupGet(unitOfWork => unitOfWork.SupportGroup).Returns(_supportGroups.Object);
            _unitOfWork.SetupGet(unitOfWork => unitOfWork.SystemAuditLog).Returns(_systemAuditLog.Object);
            _systemAuditLog.Setup(repository => repository.CreateAsync(It.IsAny<SystemAuditLog>())).Returns(Task.CompletedTask);
            _currentUser.SetupGet(user => user.Id).Returns("admin-1");
            _service = new SupportGroupService(_unitOfWork.Object, _identityService.Object, _currentUser.Object);
        }

        [Fact]
        public async Task SetMemberAsync_ActiveAgent_AddsOrUpdatesMembershipResponsibility()
        {
            const int groupId = 3;
            const string userId = "agent-1";
            var group = new SupportGroup { Id = groupId, IsActive = true };
            var user = new ApplicationUser { Id = userId, IsActive = true };

            _supportGroups.Setup(repository => repository.GetByIdAsync(groupId)).ReturnsAsync(group);
            _identityService.Setup(identity => identity.FindByIdAsync(userId)).ReturnsAsync(user);
            _identityService.Setup(identity => identity.GetUserRolesAsync(user))
                .ReturnsAsync(new List<string> { nameof(RoleEnum.Agent) });
            _supportGroups.Setup(repository => repository.SaveMemberAsync(It.Is<SupportGroupMember>(member =>
                    member.UserId == userId &&
                    member.SupportGroupId == groupId &&
                    member.Responsibility == SupportGroupResponsibility.Leader)))
                .Returns(Task.CompletedTask);
            _unitOfWork.Setup(unitOfWork => unitOfWork.CommitAsync()).ReturnsAsync(1);

            await _service.SetMemberAsync(groupId, userId, new SetSupportGroupMemberDTO
            {
                Responsibility = SupportGroupResponsibility.Leader
            });

            _supportGroups.Verify(repository => repository.SaveMemberAsync(It.IsAny<SupportGroupMember>()), Times.Once);
            _unitOfWork.Verify(unitOfWork => unitOfWork.CommitAsync(), Times.Once);
        }

        [Fact]
        public async Task SetMemberAsync_NonAgent_ThrowsValidationException()
        {
            const int groupId = 3;
            const string userId = "user-1";
            var group = new SupportGroup { Id = groupId, IsActive = true };
            var user = new ApplicationUser { Id = userId, IsActive = true };

            _supportGroups.Setup(repository => repository.GetByIdAsync(groupId)).ReturnsAsync(group);
            _identityService.Setup(identity => identity.FindByIdAsync(userId)).ReturnsAsync(user);
            _identityService.Setup(identity => identity.GetUserRolesAsync(user))
                .ReturnsAsync(new List<string> { nameof(RoleEnum.User) });

            var act = () => _service.SetMemberAsync(groupId, userId, new SetSupportGroupMemberDTO
            {
                Responsibility = SupportGroupResponsibility.Technician
            });

            await act.Should().ThrowAsync<ValidationException>();
            _supportGroups.Verify(repository => repository.SaveMemberAsync(It.IsAny<SupportGroupMember>()), Times.Never);
            _unitOfWork.Verify(unitOfWork => unitOfWork.CommitAsync(), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_UniqueName_CreatesActiveGroup()
        {
            _supportGroups.Setup(repository => repository.GetAllAsync()).ReturnsAsync(Array.Empty<SupportGroup>());
            _supportGroups.Setup(repository => repository.CreateAsync(It.Is<SupportGroup>(group =>
                    group.Name == "Network" && group.IsActive)))
                .ReturnsAsync((SupportGroup group) =>
                {
                    group.Id = 12;
                    return group;
                });
            _unitOfWork.Setup(unitOfWork => unitOfWork.CommitAsync()).ReturnsAsync(1);

            int id = await _service.CreateAsync(new CreateSupportGroupDTO
            {
                Name = "  Network  ",
                Description = "Network support"
            });

            id.Should().Be(12);
            _supportGroups.Verify(repository => repository.CreateAsync(It.IsAny<SupportGroup>()), Times.Once);
            _unitOfWork.Verify(unitOfWork => unitOfWork.CommitAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_DuplicateName_ThrowsValidationException()
        {
            _supportGroups.Setup(repository => repository.GetAllAsync()).ReturnsAsync(new[]
            {
                new SupportGroup { Id = 1, Name = "Network", IsActive = true }
            });

            var act = () => _service.CreateAsync(new CreateSupportGroupDTO { Name = " network " });

            await act.Should().ThrowAsync<ValidationException>();
            _supportGroups.Verify(repository => repository.CreateAsync(It.IsAny<SupportGroup>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_ExistingGroup_DeactivatesGroup()
        {
            const int groupId = 3;
            _supportGroups.Setup(repository => repository.GetByIdAsync(groupId)).ReturnsAsync(new SupportGroup
            {
                Id = groupId,
                Name = "Network",
                IsActive = true
            });
            _supportGroups.Setup(repository => repository.DeactivateAsync(groupId)).ReturnsAsync(true);
            _unitOfWork.Setup(unitOfWork => unitOfWork.CommitAsync()).ReturnsAsync(1);

            await _service.DeleteAsync(groupId);

            _supportGroups.Verify(repository => repository.DeactivateAsync(groupId), Times.Once);
            _unitOfWork.Verify(unitOfWork => unitOfWork.CommitAsync(), Times.Once);
        }
    }
}
