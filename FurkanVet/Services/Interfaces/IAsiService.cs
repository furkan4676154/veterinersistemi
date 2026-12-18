using FurkanVet.DTOs;

namespace FurkanVet.Services.Interfaces;

public interface IAsiService
{
    Task<List<VaccineRecordDto>> GetAccessibleVaccinesAsync(UserAccessContext user, int? petId = null);
    Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(int petId, UserAccessContext user);
    Task<ServiceResult<VaccineRecordDto>> GetByIdAsync(int id, UserAccessContext user);
    Task<ServiceResult<VaccineRecordDto>> CreateAsync(VaccineUpsertDto dto, UserAccessContext user);
    Task<ServiceResult<VaccineRecordDto>> UpdateAsync(int id, VaccineUpsertDto dto, UserAccessContext user);
    Task<ServiceResult> DeleteAsync(int id, UserAccessContext user);
}
