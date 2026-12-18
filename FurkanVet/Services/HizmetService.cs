using Microsoft.EntityFrameworkCore;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Entities;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class HizmetService : IHizmetService
{
    private readonly AppDbContext _context;

    public HizmetService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<ServiceDto>> GetAllAsync(bool onlyActive = false)
    {
        var query = _context.Services.AsNoTracking();
        if (onlyActive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<ServiceDto?> GetByIdAsync(int id)
    {
        return await _context.Services
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<ServiceDto>> CreateAsync(ServiceUpsertDto dto)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is null)
        {
            return ServiceResult<ServiceDto>.Fail(400, "Sistemde kayıtlı klinik bulunamadı.");
        }

        var entity = new Service
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            DurationMinutes = dto.DurationMinutes,
            Price = dto.Price,
            IsActive = dto.IsActive,
            ClinicId = clinic.Id
        };

        _context.Services.Add(entity);
        await _context.SaveChangesAsync();

        return ServiceResult<ServiceDto>.Ok(new ServiceDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            DurationMinutes = entity.DurationMinutes,
            Price = entity.Price,
            IsActive = entity.IsActive
        }, 201);
    }

    public async Task<ServiceResult<ServiceDto>> UpdateAsync(int id, ServiceUpsertDto dto)
    {
        var entity = await _context.Services.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult<ServiceDto>.Fail(404, "Hizmet bulunamadı.");
        }

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim();
        entity.DurationMinutes = dto.DurationMinutes;
        entity.Price = dto.Price;
        entity.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();

        return ServiceResult<ServiceDto>.Ok(new ServiceDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            DurationMinutes = entity.DurationMinutes,
            Price = entity.Price,
            IsActive = entity.IsActive
        });
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _context.Services.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Hizmet bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(409, "Bu hizmete bağlı randevu kayıtları olduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");
        }

        _context.Services.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
