using Microsoft.EntityFrameworkCore;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Entities;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class AsiService : IAsiService
{
    private readonly AppDbContext _context;

    public AsiService(AppDbContext context)
    {
        _context = context;
    }

    public static string CalculateDueStatus(DateOnly? nextDueDate, DateOnly today)
    {
        if (!nextDueDate.HasValue)
        {
            return "Tekrar Yok";
        }

        if (nextDueDate.Value < today)
        {
            return "Gecikmiş";
        }

        if (nextDueDate.Value <= today.AddDays(30))
        {
            return "Yaklaşıyor";
        }

        return "Güncel";
    }

    public async Task<List<VaccineRecordDto>> GetAccessibleVaccinesAsync(UserAccessContext user, int? petId = null)
    {
        var query = _context.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Include(v => v.Veterinary)
            .AsQueryable();

        if (!user.IsAdmin && !user.IsVeteriner)
        {
            query = query.Where(v => v.Pet.OwnerId == user.UserId);
        }

        if (petId.HasValue)
        {
            query = query.Where(v => v.PetId == petId.Value);
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var items = await query
            .OrderByDescending(v => v.AppliedDate)
            .ToListAsync();

        return items.Select(v => MapToDto(v, today)).ToList();
    }

    public async Task<ServiceResult<PetVaccineScheduleDto>> GetPetVaccineScheduleAsync(int petId, UserAccessContext user)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
                .ThenInclude(v => v.Veterinary)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<PetVaccineScheduleDto>.Fail(404, "Evcil hayvan bulunamadı.");
        }

        if (!user.IsAdmin && !user.IsVeteriner && pet.OwnerId != user.UserId)
        {
            return ServiceResult<PetVaccineScheduleDto>.Fail(403, "Bu hayvanın aşı kayıtlarını görüntüleme yetkiniz yok.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var dtos = pet.VaccineRecords
            .OrderByDescending(v => v.AppliedDate)
            .Select(v => new VaccineRecordDto
            {
                Id = v.Id,
                PetId = pet.Id,
                PetName = pet.Name,
                PetSpecies = pet.Species,
                OwnerName = pet.Owner.FullName,
                VeterinaryId = v.VeterinaryId,
                VeterinaryName = v.Veterinary?.FullName,
                VaccineName = v.VaccineName,
                AppliedDate = v.AppliedDate,
                NextDueDate = v.NextDueDate,
                Notes = v.Notes,
                DueStatus = CalculateDueStatus(v.NextDueDate, today)
            })
            .ToList();

        var schedule = new PetVaccineScheduleDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            History = dtos,
            Upcoming = dtos.Where(d => d.DueStatus == "Yaklaşıyor").OrderBy(d => d.NextDueDate).ToList(),
            Overdue = dtos.Where(d => d.DueStatus == "Gecikmiş").OrderBy(d => d.NextDueDate).ToList()
        };

        return ServiceResult<PetVaccineScheduleDto>.Ok(schedule);
    }

    public async Task<ServiceResult<VaccineRecordDto>> GetByIdAsync(int id, UserAccessContext user)
    {
        var entity = await _context.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Include(v => v.Veterinary)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (entity is null)
        {
            return ServiceResult<VaccineRecordDto>.Fail(404, "Aşı kaydı bulunamadı.");
        }

        if (!user.IsAdmin && !user.IsVeteriner && entity.Pet.OwnerId != user.UserId)
        {
            return ServiceResult<VaccineRecordDto>.Fail(403, "Bu aşı kaydına erişim yetkiniz yok.");
        }

        return ServiceResult<VaccineRecordDto>.Ok(MapToDto(entity, DateOnly.FromDateTime(DateTime.Today)));
    }

    public async Task<ServiceResult<VaccineRecordDto>> CreateAsync(VaccineUpsertDto dto, UserAccessContext user)
    {
        if (!user.IsAdmin && !user.IsVeteriner)
        {
            return ServiceResult<VaccineRecordDto>.Fail(403, "Aşı kaydı ekleme yetkiniz yok.");
        }

        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value < dto.AppliedDate)
        {
            return ServiceResult<VaccineRecordDto>.Fail(400, "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        }

        var petExists = await _context.Pets.AnyAsync(p => p.Id == dto.PetId);
        if (!petExists)
        {
            return ServiceResult<VaccineRecordDto>.Fail(404, "Seçilen evcil hayvan bulunamadı.");
        }

        var vetId = user.IsVeteriner && !user.IsAdmin ? user.VeterinaryId : dto.VeterinaryId;

        var entity = new VaccineRecord
        {
            PetId = dto.PetId,
            VeterinaryId = vetId,
            VaccineName = dto.VaccineName.Trim(),
            AppliedDate = dto.AppliedDate,
            NextDueDate = dto.NextDueDate,
            Notes = dto.Notes?.Trim()
        };

        _context.VaccineRecords.Add(entity);
        await _context.SaveChangesAsync();

        var created = await _context.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet).ThenInclude(p => p.Owner)
            .Include(v => v.Veterinary)
            .FirstAsync(v => v.Id == entity.Id);

        return ServiceResult<VaccineRecordDto>.Ok(MapToDto(created, DateOnly.FromDateTime(DateTime.Today)), 201);
    }

    public async Task<ServiceResult<VaccineRecordDto>> UpdateAsync(int id, VaccineUpsertDto dto, UserAccessContext user)
    {
        if (!user.IsAdmin && !user.IsVeteriner)
        {
            return ServiceResult<VaccineRecordDto>.Fail(403, "Aşı kaydı düzenleme yetkiniz yok.");
        }

        var entity = await _context.VaccineRecords.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult<VaccineRecordDto>.Fail(404, "Aşı kaydı bulunamadı.");
        }

        if (dto.NextDueDate.HasValue && dto.NextDueDate.Value < dto.AppliedDate)
        {
            return ServiceResult<VaccineRecordDto>.Fail(400, "Sonraki doz tarihi uygulama tarihinden önce olamaz.");
        }

        var petExists = await _context.Pets.AnyAsync(p => p.Id == dto.PetId);
        if (!petExists)
        {
            return ServiceResult<VaccineRecordDto>.Fail(404, "Seçilen evcil hayvan bulunamadı.");
        }

        entity.PetId = dto.PetId;
        entity.VaccineName = dto.VaccineName.Trim();
        entity.AppliedDate = dto.AppliedDate;
        entity.NextDueDate = dto.NextDueDate;
        entity.Notes = dto.Notes?.Trim();
        if (user.IsAdmin)
        {
            entity.VeterinaryId = dto.VeterinaryId;
        }
        else if (user.VeterinaryId.HasValue)
        {
            entity.VeterinaryId = user.VeterinaryId;
        }

        await _context.SaveChangesAsync();

        var updated = await _context.VaccineRecords
            .AsNoTracking()
            .Include(v => v.Pet).ThenInclude(p => p.Owner)
            .Include(v => v.Veterinary)
            .FirstAsync(v => v.Id == entity.Id);

        return ServiceResult<VaccineRecordDto>.Ok(MapToDto(updated, DateOnly.FromDateTime(DateTime.Today)));
    }

    public async Task<ServiceResult> DeleteAsync(int id, UserAccessContext user)
    {
        if (!user.IsAdmin && !user.IsVeteriner)
        {
            return ServiceResult.Fail(403, "Aşı kaydı silme yetkiniz yok.");
        }

        var entity = await _context.VaccineRecords.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Aşı kaydı bulunamadı.");
        }

        _context.VaccineRecords.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static VaccineRecordDto MapToDto(VaccineRecord v, DateOnly today) => new()
    {
        Id = v.Id,
        PetId = v.PetId,
        PetName = v.Pet?.Name ?? string.Empty,
        PetSpecies = v.Pet?.Species ?? string.Empty,
        OwnerName = v.Pet?.Owner?.FullName ?? string.Empty,
        VeterinaryId = v.VeterinaryId,
        VeterinaryName = v.Veterinary?.FullName,
        VaccineName = v.VaccineName,
        AppliedDate = v.AppliedDate,
        NextDueDate = v.NextDueDate,
        Notes = v.Notes,
        DueStatus = CalculateDueStatus(v.NextDueDate, today)
    };
}
