using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.ServicesContracts;
using System;
using System.Collections.Generic;
using System.Text;
using DeskFlow.Core.Domain.RepositoriesContracts;
using DeskFlow.Core.DTOs.SLADTOs;
using DeskFlow.Core.Mappings;
using DeskFlow.Core.DTOs.shared;

namespace DeskFlow.Core.Services
{
    public  class SLAService : ISLAService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public SLAService(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }


        public async Task<int> CreateSLA(SLACreateDTO createDTO)
        {
            var setting = createDTO.ToEntity();

            await _unitOfWork.SLASetting.CreateAsync(setting);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SLA",
                Action = "Created",
                NewValue = $"Priority: {setting.Priority}, ResponseMinutes: {setting.ResponseTimeMinutes}, ResolutionMinutes: {setting.ResolutionTimeMinutes}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
            return setting.Id;
        }

        public async Task DeleteSLA(int id)
        {
            var existing = await _unitOfWork.SLASetting.GetByIdAsync(id);
            await _unitOfWork.SLASetting.DeleteAsync(id);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SLA",
                EntityId = id.ToString(),
                Action = "Deleted",
                OldValue = existing == null ? null : $"Priority: {existing.Priority}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
        }

        public async Task<IEnumerable<SLASetting>> GetAllSLA()
        {
            return await _unitOfWork.SLASetting.GetAllAsync();
        }

        public Task<SLASetting?> GetSLAById(int id)
        {
            return _unitOfWork.SLASetting.GetByIdAsync(id);
        }

        public async Task UpdateSLA(SLASetting setting)
        {
            var existing = await _unitOfWork.SLASetting.GetByIdAsync(setting.Id);
            await _unitOfWork.SLASetting.UpdateAsync(setting);
            await _unitOfWork.SystemAuditLog.CreateAsync(new SystemAuditLog
            {
                EntityType = "SLA",
                EntityId = setting.Id.ToString(),
                Action = "Updated",
                OldValue = existing == null ? null : $"Priority: {existing.Priority}, ResponseMinutes: {existing.ResponseTimeMinutes}, ResolutionMinutes: {existing.ResolutionTimeMinutes}",
                NewValue = $"Priority: {setting.Priority}, ResponseMinutes: {setting.ResponseTimeMinutes}, ResolutionMinutes: {setting.ResolutionTimeMinutes}",
                PerformedById = _currentUser.Id,
                OccurredAt = DateTime.UtcNow
            });
            await _unitOfWork.CommitAsync();
        }
    }
}
