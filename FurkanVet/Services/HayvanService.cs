using Microsoft.EntityFrameworkCore;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Entities;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class HayvanService : IHayvanService
{
    private readonly AppDbContext _context;

    public HayvanService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<PetDto>> GetAccessiblePetsAsync(UserAccessContext user)
    {
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .AsQueryable();

        if (!user.IsAdmin && !user.IsVeteriner)
        {
            query = query.Where(p => p.OwnerId == user.UserId);
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PetDto
            {
                Id = p.Id,
                Name = p.Name,
                Species = p.Species,
                Breed = p.Breed,
                Gender = p.Gender,
                BirthDate = p.BirthDate,
                WeightKg = p.WeightKg,
                Notes = p.Notes,
                OwnerId = p.OwnerId,
                OwnerName = p.Owner.FullName,
                OwnerEmail = p.Owner.Email ?? string.Empty
            })
            .ToListAsync();
    }

    public async Task<ServiceResult<PetDto>> GetByIdAsync(int id, UserAccessContext user)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return ServiceResult<PetDto>.Fail(404, "Evcil hayvan bulunamadı.");
        }

        if (!CanViewPet(pet, user))
        {
            return ServiceResult<PetDto>.Fail(403, "Bu evcil hayvana erişim yetkiniz yok.");
        }

        return ServiceResult<PetDto>.Ok(MapToDto(pet));
    }

    public async Task<ServiceResult<PetDetailsDto>> GetDetailsAsync(int id, UserAccessContext user)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
                .ThenInclude(v => v.Veterinary)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinary)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Service)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.ExaminationNote)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null)
        {
            return ServiceResult<PetDetailsDto>.Fail(404, "Evcil hayvan bulunamadı.");
        }

        if (!CanViewPet(pet, user))
        {
            return ServiceResult<PetDetailsDto>.Fail(403, "Bu evcil hayvanın detaylarını görüntüleme yetkiniz yok.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var details = new PetDetailsDto
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            Gender = pet.Gender,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = pet.Notes,
            OwnerId = pet.OwnerId,
            OwnerName = pet.Owner.FullName,
            OwnerEmail = pet.Owner.Email ?? string.Empty,
            Vaccines = pet.VaccineRecords
                .OrderByDescending(v => v.AppliedDate)
                .Select(v => new VaccineRecordDto
                {
                    Id = v.Id,
                    PetId = v.PetId,
                    PetName = pet.Name,
                    PetSpecies = pet.Species,
                    OwnerName = pet.Owner.FullName,
                    VeterinaryId = v.VeterinaryId,
                    VeterinaryName = v.Veterinary?.FullName,
                    VaccineName = v.VaccineName,
                    AppliedDate = v.AppliedDate,
                    NextDueDate = v.NextDueDate,
                    Notes = v.Notes,
                    DueStatus = AsiService.CalculateDueStatus(v.NextDueDate, today)
                })
                .ToList(),
            Appointments = pet.Appointments
                .OrderByDescending(a => a.AppointmentDate)
                .ThenByDescending(a => a.StartTime)
                .Select(a => new AppointmentDto
                {
                    Id = a.Id,
                    PetId = a.PetId,
                    PetName = pet.Name,
                    PetSpecies = pet.Species,
                    OwnerId = pet.OwnerId,
                    OwnerName = pet.Owner.FullName,
                    VeterinaryId = a.VeterinaryId,
                    VeterinaryName = a.Veterinary.FullName,
                    ServiceId = a.ServiceId,
                    ServiceName = a.Service.Name,
                    ServiceDurationMinutes = a.Service.DurationMinutes,
                    ServicePrice = a.Service.Price,
                    AppointmentDate = a.AppointmentDate,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    Status = a.Status,
                    StatusLabel = a.Status.ToTurkishLabel(),
                    Notes = a.Notes,
                    ExaminationNote = a.ExaminationNote is null ? null : new ExaminationNoteDto
                    {
                        Id = a.ExaminationNote.Id,
                        AppointmentId = a.ExaminationNote.AppointmentId,
                        Diagnosis = a.ExaminationNote.Diagnosis,
                        Treatment = a.ExaminationNote.Treatment,
                        Prescription = a.ExaminationNote.Prescription,
                        Notes = a.ExaminationNote.Notes,
                        CreatedAt = a.ExaminationNote.CreatedAt
                    }
                })
                .ToList()
        };

        return ServiceResult<PetDetailsDto>.Ok(details);
    }

    public async Task<ServiceResult<PetDto>> CreateAsync(PetUpsertDto dto, UserAccessContext user)
    {
        if (!user.IsAuthenticated)
        {
            return ServiceResult<PetDto>.Fail(401, "Oturum açmanız gerekiyor.");
        }

        string ownerId;
        if (user.IsAdmin && !string.IsNullOrWhiteSpace(dto.OwnerId))
        {
            var ownerExists = await _context.Users.AnyAsync(u => u.Id == dto.OwnerId);
            if (!ownerExists)
            {
                return ServiceResult<PetDto>.Fail(400, "Seçilen hayvan sahibi bulunamadı.");
            }
            ownerId = dto.OwnerId;
        }
        else
        {
            ownerId = user.UserId;
        }

        var entity = new Pet
        {
            Name = dto.Name.Trim(),
            Species = dto.Species.Trim(),
            Breed = dto.Breed?.Trim(),
            Gender = dto.Gender?.Trim(),
            BirthDate = dto.BirthDate,
            WeightKg = dto.WeightKg,
            Notes = dto.Notes?.Trim(),
            OwnerId = ownerId
        };

        _context.Pets.Add(entity);
        await _context.SaveChangesAsync();

        var created = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstAsync(p => p.Id == entity.Id);

        return ServiceResult<PetDto>.Ok(MapToDto(created), 201);
    }

    public async Task<ServiceResult<PetDto>> UpdateAsync(int id, PetUpsertDto dto, UserAccessContext user)
    {
        var entity = await _context.Pets
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (entity is null)
        {
            return ServiceResult<PetDto>.Fail(404, "Evcil hayvan bulunamadı.");
        }

        if (!user.IsAdmin && entity.OwnerId != user.UserId)
        {
            return ServiceResult<PetDto>.Fail(403, "Sadece kendi evcil hayvanlarınızı düzenleyebilirsiniz.");
        }

        entity.Name = dto.Name.Trim();
        entity.Species = dto.Species.Trim();
        entity.Breed = dto.Breed?.Trim();
        entity.Gender = dto.Gender?.Trim();
        entity.BirthDate = dto.BirthDate;
        entity.WeightKg = dto.WeightKg;
        entity.Notes = dto.Notes?.Trim();

        if (user.IsAdmin && !string.IsNullOrWhiteSpace(dto.OwnerId))
        {
            var ownerExists = await _context.Users.AnyAsync(u => u.Id == dto.OwnerId);
            if (!ownerExists)
            {
                return ServiceResult<PetDto>.Fail(400, "Seçilen hayvan sahibi bulunamadı.");
            }
            entity.OwnerId = dto.OwnerId;
        }

        await _context.SaveChangesAsync();

        var updated = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstAsync(p => p.Id == entity.Id);

        return ServiceResult<PetDto>.Ok(MapToDto(updated));
    }

    public async Task<ServiceResult> DeleteAsync(int id, UserAccessContext user)
    {
        var entity = await _context.Pets.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Evcil hayvan bulunamadı.");
        }

        if (!user.IsAdmin && entity.OwnerId != user.UserId)
        {
            return ServiceResult.Fail(403, "Sadece kendi evcil hayvanlarınızı silebilirsiniz.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == id);
        var hasVaccines = await _context.VaccineRecords.AnyAsync(v => v.PetId == id);
        if (hasAppointments || hasVaccines)
        {
            return ServiceResult.Fail(409, "Bu evcil hayvana ait randevu veya aşı kaydı bulunduğu için silinemez.");
        }

        _context.Pets.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<PetDto>> FindAccessiblePetsByNameAsync(string petName, UserAccessContext user)
    {
        var normalized = petName.Trim().ToLower();
        var query = _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Where(p => p.Name.ToLower() == normalized);

        if (!user.IsAdmin && !user.IsVeteriner)
        {
            query = query.Where(p => p.OwnerId == user.UserId);
        }

        var results = await query.OrderBy(p => p.Id).ToListAsync();
        if (results.Count == 0)
        {
            var partialQuery = _context.Pets
                .AsNoTracking()
                .Include(p => p.Owner)
                .Where(p => p.Name.ToLower().Contains(normalized));

            if (!user.IsAdmin && !user.IsVeteriner)
            {
                partialQuery = partialQuery.Where(p => p.OwnerId == user.UserId);
            }

            results = await partialQuery.OrderBy(p => p.Id).ToListAsync();
        }

        return results.Select(MapToDto).ToList();
    }

    private static bool CanViewPet(Pet pet, UserAccessContext user) =>
        user.IsAdmin || user.IsVeteriner || pet.OwnerId == user.UserId;

    private static PetDto MapToDto(Pet p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Species = p.Species,
        Breed = p.Breed,
        Gender = p.Gender,
        BirthDate = p.BirthDate,
        WeightKg = p.WeightKg,
        Notes = p.Notes,
        OwnerId = p.OwnerId,
        OwnerName = p.Owner?.FullName ?? string.Empty,
        OwnerEmail = p.Owner?.Email ?? string.Empty
    };
}
