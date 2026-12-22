using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.UsersDTOs;
using DeskFlow.Core.Exceptions;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.ServicesContracts;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using DeskFlow.Core.DTOs.shared;
namespace DeskFlow.Core.Services
{
    public class UserService : IUserService
    {
        private readonly IIdentityService _identityService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        public UserService(IIdentityService identityService, IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
           _identityService = identityService;
           _unitOfWork = unitOfWork;
           _currentUser = currentUser;
        }




        public async Task<ApplicationUser> RegisterUserAsync(RegisterUserDTO registerDTO)
        {
            var existingUser = await _identityService.FindByEmailAsync(registerDTO.Email);

            if (existingUser != null)
            {
                throw new ValidationException("Email already exists.");
            }

            if (!await _identityService.RoleExistsAsync(registerDTO.Role))
            {
                throw new ValidationException("Specified role does not exist");
            }

            ApplicationUser newUser = registerDTO.ToEntity();

            var result = await _identityService.CreateUserAsync(newUser, registerDTO.Password);

            if (!result.Succeeded)
            {
                throw new ValidationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            result = await _identityService.AddToRoleAsync(newUser, registerDTO.Role);

            if (!result.Succeeded)
            {
                throw new ValidationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "User",
                EntityId = newUser.Id,
                Action = "Created",
                NewValue = $"Email: {newUser.Email}, FullName: {newUser.FullName}, Role: {registerDTO.Role}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();

            return newUser;

        }

        public async Task<IdentityResult> UpdateUserAsync(string Id, UpdateUserDTO updateDTO)
        {
            ApplicationUser? userToUpdate = await _identityService.FindByIdAsync(Id);

            if (userToUpdate == null)
            {
                throw new NotFoundException("User not found");
            }

            var oldEmail = userToUpdate.Email;
            var oldFullName = userToUpdate.FullName;
            var oldRoles = await _identityService.GetUserRolesAsync(userToUpdate);
            updateDTO.ApplyTo(userToUpdate);

            if(oldRoles.FirstOrDefault() != updateDTO.Role)
            {
                if (!await _identityService.RoleExistsAsync(updateDTO.Role))
                {
                    throw new ValidationException("Specified role does not exist");
                }
                await _identityService.RemoveFromRolesAsync(userToUpdate, oldRoles.First());
                await _identityService.AddToRoleAsync(userToUpdate, updateDTO.Role);
            }

            var result = await _identityService.UpdateUserAsync(userToUpdate);
            if (result.Succeeded)
            {
                await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
                {
                    EntityType = "User",
                    EntityId = Id,
                    Action = "Updated",
                    OldValue = $"Email: {oldEmail}, FullName: {oldFullName}, Roles: {string.Join(", ", oldRoles)}",
                    NewValue = $"Email: {userToUpdate.Email}, FullName: {userToUpdate.FullName}, Role: {updateDTO.Role}",
                    PerformedById = _currentUser.Id,
                    OccurredAt = DateTime.UtcNow
                });
                await _unitOfWork.CommitAsync();
            }
            return result;
        }

        public async Task<IdentityResult> DeactivateUserAsync(string Id)
        {
            ApplicationUser? userToDelete = await _identityService.FindByIdAsync(Id);
            if (userToDelete == null)
            {
                throw new NotFoundException("User not found");
            }
            userToDelete.IsActive = false;
            var result = await _identityService.UpdateUserAsync(userToDelete);
            if (result.Succeeded)
            {
                await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
                {
                    EntityType = "User",
                    EntityId = Id,
                    Action = "Deactivated",
                    OldValue = "IsActive: true",
                    NewValue = "IsActive: false",
                    PerformedById = _currentUser.Id,
                    OccurredAt = DateTime.UtcNow
                });
                await _unitOfWork.CommitAsync();
            }
            return result;
        }

        public async Task<UserResponseDTO> GetUserByIdAsync(string Id)
        {
            var user =  await _unitOfWork.User.GetUserByIdAsync(Id);
            if (user == null)
            {
                throw new NotFoundException("User not found");
            }
            return user;
        }

        public async Task<List<UserResponseDTO>> GetAllUsersAsync(UsersQueryParameters query)
        {
            return await _unitOfWork.User.GetAllUsersAsync(query);
        }
    }

    }



