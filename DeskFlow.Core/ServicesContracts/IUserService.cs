using DeskFlow.Core.DTOs.UsersDTOs;
using Microsoft.AspNetCore.Identity;
using DeskFlow.Core.Domain.IdentityEntity;

namespace DeskFlow.Core.ServicesContracts
{
    public interface IUserService
    {
        public Task<ApplicationUser> RegisterUserAsync(RegisterUserDTO registerDTO);
        public Task<IdentityResult> UpdateUserAsync(string Id,UpdateUserDTO updateDTO);

        public Task<IdentityResult> DeactivateUserAsync(string Id);

        public Task<UserResponseDTO> GetUserByIdAsync(string Id);

        public Task<List<UserResponseDTO>> GetAllUsersAsync(UsersQueryParameters query);
    }
}
