using FurkanVet.DTOs;

namespace FurkanVet.Services.Interfaces;

public interface IHizmetService
{
    Task<List<ServiceDto>> GetAllAsync(bool onlyActive = false);
    Task<ServiceDto?> GetByIdAsync(int id);
    Task<ServiceResult<ServiceDto>> CreateAsync(ServiceUpsertDto dto);
    Task<ServiceResult<ServiceDto>> UpdateAsync(int id, ServiceUpsertDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
