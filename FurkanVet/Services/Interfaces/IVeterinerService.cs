using FurkanVet.DTOs;

namespace FurkanVet.Services.Interfaces;

public interface IVeterinerService
{
    Task<PagedResultDto<VeterinaryDto>> GetPagedAsync(string? search = null, int? serviceId = null, bool onlyActive = false, int page = 1, int pageSize = 20);
    Task<List<VeterinaryDto>> GetAllAsync(bool onlyActive = false);
    Task<VeterinaryDto?> GetByIdAsync(int id);
    Task<ServiceResult<VeterinaryDto>> CreateAsync(VeterinaryUpsertDto dto);
    Task<ServiceResult<VeterinaryDto>> UpdateAsync(int id, VeterinaryUpsertDto dto);
    Task<ServiceResult> DeleteAsync(int id);

    Task<List<AvailabilityDto>> GetAvailabilitiesAsync(int veterinaryId);
    Task<ServiceResult<AvailabilityDto>> AddAvailabilityAsync(int veterinaryId, AvailabilityCreateDto dto, UserAccessContext user);
    Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, UserAccessContext user);
}
