using FurkanVet.DTOs;

namespace FurkanVet.Services.Interfaces;

public interface IHayvanService
{
    Task<List<PetDto>> GetAccessiblePetsAsync(UserAccessContext user);
    Task<ServiceResult<PetDetailsDto>> GetDetailsAsync(int id, UserAccessContext user);
    Task<ServiceResult<PetDto>> GetByIdAsync(int id, UserAccessContext user);
    Task<ServiceResult<PetDto>> CreateAsync(PetUpsertDto dto, UserAccessContext user);
    Task<ServiceResult<PetDto>> UpdateAsync(int id, PetUpsertDto dto, UserAccessContext user);
    Task<ServiceResult> DeleteAsync(int id, UserAccessContext user);
    Task<List<PetDto>> FindAccessiblePetsByNameAsync(string petName, UserAccessContext user);
}
