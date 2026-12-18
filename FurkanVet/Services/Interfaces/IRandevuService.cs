using FurkanVet.DTOs;
using FurkanVet.Models.Enums;

namespace FurkanVet.Services.Interfaces;

public interface IRandevuService
{
    Task<ServiceResult<AvailableSlotsResponseDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date);
    Task<List<AppointmentDto>> GetAccessibleAppointmentsAsync(UserAccessContext user, AppointmentStatus? status = null, DateOnly? date = null);
    Task<ServiceResult<AppointmentDto>> GetByIdAsync(int id, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> CreateAsync(AppointmentCreateDto dto, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> UpdateAsync(int id, AppointmentUpdateDto dto, UserAccessContext user);
    Task<ServiceResult> DeleteAsync(int id, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> ApproveAsync(int id, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> RejectAsync(int id, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> CancelAsync(int id, UserAccessContext user);
    Task<ServiceResult<AppointmentDto>> CompleteWithNoteAsync(int id, ExaminationNoteCreateDto noteDto, UserAccessContext user);
}
