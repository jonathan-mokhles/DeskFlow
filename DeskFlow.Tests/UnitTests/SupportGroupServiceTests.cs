using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.Domain.IdentityEntity;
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
        private readonly ISupportGroupService _service;

        public SupportGroupServiceTests()
        {
            _unitOfWork.SetupGet(unitOfWork => unitOfWork.SupportGroup).Returns(_supportGroups.Object);
            _service = new SupportGroupService(_unitOfWork.Object, _identityService.Object);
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
    }
}
