using System;
using System.Collections.Generic;
using System.Text;
using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.ServicesContracts;
using DeskFlow.Core.DTOs.DepartmentDTO;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.DTOs.shared;

namespace DeskFlow.Core.Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DepartmentService(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<DepartmentResponseDTO> CreateDepartmentAsync(DepartmentCreateDTO createDTO)
        {
            var department = await _unitOfWork.Department.CreateAsync(createDTO.ToEntity());
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "Department",
                Action = "Created",
                NewValue = $"Name: {department.Name}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
            return department;
        }

        public async Task DeleteDepartmentAsync(int Id)
        {
            await _unitOfWork.Department.DeleteAsync(Id);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "Department",
                EntityId = Id.ToString(),
                Action = "Deleted",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
        }

        public async Task<IEnumerable<DepartmentResponseDTO>> GetAllDepartmentsAsync()
        {
            return await _unitOfWork.Department.GetAllAsync();
        }
    }
}
