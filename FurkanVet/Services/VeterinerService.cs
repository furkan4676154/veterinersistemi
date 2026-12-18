using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FurkanVet.Models;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Helpers;
using FurkanVet.Models.Entities;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class VeterinerService : IVeterinerService
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerService(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<PagedResultDto<VeterinaryDto>> GetPagedAsync(
        string? search = null,
        int? serviceId = null,
        bool onlyActive = false,
        int page = 1,
        int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinaryServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(v =>
                v.FullName.ToLower().Contains(term) ||
                v.Specialty.ToLower().Contains(term));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinaryServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var totalCount = await query.CountAsync();
        var entities = await query
            .OrderBy(v => v.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultDto<VeterinaryDto>
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = entities.Select(MapToDto).ToList()
        };
    }

    public async Task<List<VeterinaryDto>> GetAllAsync(bool onlyActive = false)
    {
        var paged = await GetPagedAsync(onlyActive: onlyActive, page: 1, pageSize: 50);
        return paged.Items;
    }

    public async Task<VeterinaryDto?> GetByIdAsync(int id)
    {
        var entity = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinaryServices)
                .ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        return entity is null ? null : MapToDto(entity);
    }

    public async Task<ServiceResult<VeterinaryDto>> CreateAsync(VeterinaryUpsertDto dto)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic is null)
        {
            return ServiceResult<VeterinaryDto>.Fail(400, "Sistemde kayıtlı klinik bulunamadı.");
        }

        var email = dto.Email.Trim();
        var existingVetEmail = await _context.Veterinarians.AnyAsync(v => v.Email.ToLower() == email.ToLower());
        if (existingVetEmail)
        {
            return ServiceResult<VeterinaryDto>.Fail(409, "Bu e-posta adresi ile kayıtlı bir veteriner zaten mevcut.");
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = dto.FullName.Trim(),
                PhoneNumber = dto.Phone?.Trim(),
                EmailConfirmed = true
            };
            var password = string.IsNullOrWhiteSpace(dto.Password) ? "Vet123!" : dto.Password;
            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
                return ServiceResult<VeterinaryDto>.Fail(400, $"Veteriner kullanıcı hesabı oluşturulamadı: {errors}");
            }
            await _userManager.AddToRoleAsync(user, Roller.Veteriner);
        }
        else if (!await _userManager.IsInRoleAsync(user, Roller.Veteriner))
        {
            await _userManager.AddToRoleAsync(user, Roller.Veteriner);
        }

        var entity = new Veterinary
        {
            FullName = dto.FullName.Trim(),
            Specialty = dto.Specialty.Trim(),
            Email = email,
            Phone = dto.Phone?.Trim(),
            IsActive = dto.IsActive,
            ClinicId = clinic.Id,
            UserId = user.Id
        };

        _context.Veterinarians.Add(entity);
        await _context.SaveChangesAsync();

        var serviceIds = dto.SelectedServiceIds.Distinct().ToList();
        if (serviceIds.Count > 0)
        {
            var validServiceIds = await _context.Services
                .Where(s => serviceIds.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync();

            foreach (var sId in validServiceIds)
            {
                _context.VeterinaryServices.Add(new Models.Entities.VeterinaryService
                {
                    VeterinaryId = entity.Id,
                    ServiceId = sId
                });
            }
            await _context.SaveChangesAsync();
        }

        var created = await GetByIdAsync(entity.Id);
        return ServiceResult<VeterinaryDto>.Ok(created!, 201);
    }

    public async Task<ServiceResult<VeterinaryDto>> UpdateAsync(int id, VeterinaryUpsertDto dto)
    {
        var entity = await _context.Veterinarians
            .Include(v => v.VeterinaryServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (entity is null)
        {
            return ServiceResult<VeterinaryDto>.Fail(404, "Veteriner bulunamadı.");
        }

        var email = dto.Email.Trim();
        var emailConflict = await _context.Veterinarians
            .AnyAsync(v => v.Id != id && v.Email.ToLower() == email.ToLower());
        if (emailConflict)
        {
            return ServiceResult<VeterinaryDto>.Fail(409, "Bu e-posta adresi başka bir veteriner tarafından kullanılıyor.");
        }

        entity.FullName = dto.FullName.Trim();
        entity.Specialty = dto.Specialty.Trim();
        entity.Email = email;
        entity.Phone = dto.Phone?.Trim();
        entity.IsActive = dto.IsActive;

        // Hizmet eşleşmelerini güncelle
        _context.VeterinaryServices.RemoveRange(entity.VeterinaryServices);
        var distinctServiceIds = dto.SelectedServiceIds.Distinct().ToList();
        var validServiceIds = await _context.Services
            .Where(s => distinctServiceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var sId in validServiceIds)
        {
            _context.VeterinaryServices.Add(new Models.Entities.VeterinaryService
            {
                VeterinaryId = entity.Id,
                ServiceId = sId
            });
        }

        await _context.SaveChangesAsync();

        var updated = await GetByIdAsync(entity.Id);
        return ServiceResult<VeterinaryDto>.Ok(updated!);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var entity = await _context.Veterinarians.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Veteriner bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinaryId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(409, "Bu veterinere bağlı randevu kayıtları olduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");
        }

        _context.Veterinarians.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<List<AvailabilityDto>> GetAvailabilitiesAsync(int veterinaryId)
    {
        var items = await _context.VeterinaryAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinaryId == veterinaryId)
            .ToListAsync();

        return items
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new AvailabilityDto
            {
                Id = a.Id,
                VeterinaryId = a.VeterinaryId,
                DayOfWeek = a.DayOfWeek,
                DayName = TarihYardimci.GetDayName(a.DayOfWeek),
                StartTime = a.StartTime,
                EndTime = a.EndTime
            })
            .ToList();
    }

    public async Task<ServiceResult<AvailabilityDto>> AddAvailabilityAsync(int veterinaryId, AvailabilityCreateDto dto, UserAccessContext user)
    {
        if (!user.IsAdmin && !(user.IsVeteriner && user.VeterinaryId == veterinaryId))
        {
            return ServiceResult<AvailabilityDto>.Fail(403, "Sadece kendi müsaitlik saatlerinizi yönetebilirsiniz.");
        }

        if (dto.EndTime <= dto.StartTime)
        {
            return ServiceResult<AvailabilityDto>.Fail(400, "Bitiş saati başlangıç saatinden büyük olmalıdır.");
        }

        var vet = await _context.Veterinarians
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinaryId);
        if (vet is null)
        {
            return ServiceResult<AvailabilityDto>.Fail(404, "Veteriner bulunamadı.");
        }

        if (dto.StartTime < vet.Clinic.OpeningTime || dto.EndTime > vet.Clinic.ClosingTime)
        {
            return ServiceResult<AvailabilityDto>.Fail(400,
                $"Müsaitlik saatleri klinik çalışma saatleri ({vet.Clinic.OpeningTime:hh\\:mm} - {vet.Clinic.ClosingTime:hh\\:mm}) içinde olmalıdır.");
        }

        var existingForDay = await _context.VeterinaryAvailabilities
            .Where(a => a.VeterinaryId == veterinaryId && a.DayOfWeek == dto.DayOfWeek)
            .ToListAsync();

        if (existingForDay.Any(a => dto.StartTime < a.EndTime && dto.EndTime > a.StartTime))
        {
            return ServiceResult<AvailabilityDto>.Fail(409, "Bu gün için girilen saat aralığı mevcut bir müsaitlik kaydıyla çakışıyor.");
        }

        var entity = new VeterinaryAvailability
        {
            VeterinaryId = veterinaryId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime
        };

        _context.VeterinaryAvailabilities.Add(entity);
        await _context.SaveChangesAsync();

        return ServiceResult<AvailabilityDto>.Ok(new AvailabilityDto
        {
            Id = entity.Id,
            VeterinaryId = entity.VeterinaryId,
            DayOfWeek = entity.DayOfWeek,
            DayName = TarihYardimci.GetDayName(entity.DayOfWeek),
            StartTime = entity.StartTime,
            EndTime = entity.EndTime
        }, 201);
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, UserAccessContext user)
    {
        var entity = await _context.VeterinaryAvailabilities.FindAsync(availabilityId);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Müsaitlik kaydı bulunamadı.");
        }

        if (!user.IsAdmin && !(user.IsVeteriner && user.VeterinaryId == entity.VeterinaryId))
        {
            return ServiceResult.Fail(403, "Bu müsaitlik kaydını silme yetkiniz yok.");
        }

        _context.VeterinaryAvailabilities.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static VeterinaryDto MapToDto(Veterinary v) => new()
    {
        Id = v.Id,
        FullName = v.FullName,
        Specialty = v.Specialty,
        Email = v.Email,
        Phone = v.Phone,
        IsActive = v.IsActive,
        ServiceIds = v.VeterinaryServices.Select(vs => vs.ServiceId).ToList(),
        ServiceNames = v.VeterinaryServices
            .Where(vs => vs.Service != null)
            .Select(vs => vs.Service.Name)
            .OrderBy(n => n)
            .ToList(),
        Availabilities = v.Availabilities
            .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)a.DayOfWeek)
            .ThenBy(a => a.StartTime)
            .Select(a => new AvailabilityDto
            {
                Id = a.Id,
                VeterinaryId = a.VeterinaryId,
                DayOfWeek = a.DayOfWeek,
                DayName = TarihYardimci.GetDayName(a.DayOfWeek),
                StartTime = a.StartTime,
                EndTime = a.EndTime
            })
            .ToList()
    };
}
