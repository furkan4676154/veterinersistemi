using Microsoft.EntityFrameworkCore;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Entities;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Services;

public class RandevuService : IRandevuService
{
    private static readonly SemaphoreSlim BookingLock = new(1, 1);
    private readonly AppDbContext _context;

    public RandevuService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<AvailableSlotsResponseDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.IsActive);

        if (service is null)
        {
            return ServiceResult<AvailableSlotsResponseDto>.Fail(404, "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var vets = await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive && v.VeterinaryServices.Any(vs => vs.ServiceId == serviceId))
            .Include(v => v.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.AppointmentDate == date &&
                        (a.Status == AppointmentStatus.Bekliyor ||
                         a.Status == AppointmentStatus.Onaylandi ||
                         a.Status == AppointmentStatus.Tamamlandi))
            .Select(a => new { a.VeterinaryId, a.StartTime, a.EndTime })
            .ToListAsync();

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(15);
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        var response = new AvailableSlotsResponseDto
        {
            ServiceId = service.Id,
            ServiceName = service.Name,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Date = date
        };

        foreach (var vet in vets)
        {
            var vetBlocked = existingAppointments.Where(a => a.VeterinaryId == vet.Id).ToList();
            var slots = new List<string>();

            foreach (var avail in vet.Availabilities.OrderBy(a => a.StartTime))
            {
                var windowStart = avail.StartTime < service.Clinic.OpeningTime ? service.Clinic.OpeningTime : avail.StartTime;
                var windowEnd = avail.EndTime > service.Clinic.ClosingTime ? service.Clinic.ClosingTime : avail.EndTime;

                for (var t = windowStart; t + duration <= windowEnd; t += step)
                {
                    if (date < today || (date == today && t <= now.TimeOfDay))
                    {
                        continue;
                    }

                    var slotEnd = t + duration;
                    var overlaps = vetBlocked.Any(b => t < b.EndTime && slotEnd > b.StartTime);
                    if (!overlaps)
                    {
                        slots.Add($"{t:hh\\:mm}");
                    }
                }
            }

            if (slots.Count > 0)
            {
                response.Veterinarians.Add(new AvailableVeterinarySlotDto
                {
                    VeterinaryId = vet.Id,
                    VeterinaryName = vet.FullName,
                    Specialty = vet.Specialty,
                    AvailableTimes = slots
                });
            }
        }

        return ServiceResult<AvailableSlotsResponseDto>.Ok(response);
    }

    public async Task<List<AppointmentDto>> GetAccessibleAppointmentsAsync(
        UserAccessContext user,
        AppointmentStatus? status = null,
        DateOnly? date = null)
    {
        var query = BuildBaseQuery();

        if (user.IsAdmin)
        {
            // Admin tüm randevuları görebilir
        }
        else if (user.IsVeteriner)
        {
            if (!user.VeterinaryId.HasValue)
            {
                return [];
            }
            query = query.Where(a => a.VeterinaryId == user.VeterinaryId.Value);
        }
        else
        {
            query = query.Where(a => a.Pet.OwnerId == user.UserId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (date.HasValue)
        {
            query = query.Where(a => a.AppointmentDate == date.Value);
        }

        var list = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return list
            .OrderByDescending(a => a.AppointmentDate)
            .ThenBy(a => a.StartTime)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<ServiceResult<AppointmentDto>> GetByIdAsync(int id, UserAccessContext user)
    {
        var entity = await BuildBaseQuery().FirstOrDefaultAsync(a => a.Id == id);
        if (entity is null)
        {
            return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
        }

        if (!CanAccessAppointment(entity, user))
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Bu randevuyu görüntüleme yetkiniz yok.");
        }

        return ServiceResult<AppointmentDto>.Ok(MapToDto(entity));
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAsync(AppointmentCreateDto dto, UserAccessContext user)
    {
        if (!user.IsAuthenticated)
        {
            return ServiceResult<AppointmentDto>.Fail(401, "Randevu oluşturmak için oturum açmanız gerekiyor.");
        }

        await BookingLock.WaitAsync();
        try
        {
            var validation = await ValidateBookingAsync(dto, user, excludeAppointmentId: null);
            if (!validation.Succeeded)
            {
                return ServiceResult<AppointmentDto>.Fail(validation.StatusCode, validation.ErrorMessage!);
            }

            var (clinicId, endTime) = validation.Data;

            var entity = new Appointment
            {
                ClinicId = clinicId,
                PetId = dto.PetId,
                VeterinaryId = dto.VeterinaryId,
                ServiceId = dto.ServiceId,
                AppointmentDate = dto.AppointmentDate,
                StartTime = dto.StartTime,
                EndTime = endTime,
                Status = AppointmentStatus.Bekliyor,
                Notes = dto.Notes?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(entity);
            await _context.SaveChangesAsync();

            var created = await BuildBaseQuery().FirstAsync(a => a.Id == entity.Id);
            return ServiceResult<AppointmentDto>.Ok(MapToDto(created), 201);
        }
        finally
        {
            BookingLock.Release();
        }
    }

    public async Task<ServiceResult<AppointmentDto>> UpdateAsync(int id, AppointmentUpdateDto dto, UserAccessContext user)
    {
        if (!user.IsAdmin)
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Randevu güncelleme yetkisi sadece yöneticiye aittir.");
        }

        await BookingLock.WaitAsync();
        try
        {
            var entity = await _context.Appointments.FindAsync(id);
            if (entity is null)
            {
                return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
            }

            // İptal veya reddedildi durumunda saat çakışması bloklamaz; ancak aktif durumlar için doğrula
            TimeSpan endTime;
            if (dto.Status.BlocksTimeSlot())
            {
                var validation = await ValidateBookingAsync(dto, user, excludeAppointmentId: id, allowPastDateForAdmin: true);
                if (!validation.Succeeded)
                {
                    return ServiceResult<AppointmentDto>.Fail(validation.StatusCode, validation.ErrorMessage!);
                }
                endTime = validation.Data.EndTime;
            }
            else
            {
                var service = await _context.Services.FindAsync(dto.ServiceId);
                if (service is null)
                {
                    return ServiceResult<AppointmentDto>.Fail(404, "Seçilen hizmet bulunamadı.");
                }
                endTime = dto.StartTime + TimeSpan.FromMinutes(service.DurationMinutes);
            }

            entity.PetId = dto.PetId;
            entity.ServiceId = dto.ServiceId;
            entity.VeterinaryId = dto.VeterinaryId;
            entity.AppointmentDate = dto.AppointmentDate;
            entity.StartTime = dto.StartTime;
            entity.EndTime = endTime;
            entity.Status = dto.Status;
            entity.Notes = dto.Notes?.Trim();

            await _context.SaveChangesAsync();

            var updated = await BuildBaseQuery().FirstAsync(a => a.Id == entity.Id);
            return ServiceResult<AppointmentDto>.Ok(MapToDto(updated));
        }
        finally
        {
            BookingLock.Release();
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id, UserAccessContext user)
    {
        if (!user.IsAdmin)
        {
            return ServiceResult.Fail(403, "Randevu silme yetkisi sadece yöneticiye aittir.");
        }

        var entity = await _context.Appointments.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult.Fail(404, "Randevu bulunamadı.");
        }

        _context.Appointments.Remove(entity);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<AppointmentDto>> ApproveAsync(int id, UserAccessContext user)
    {
        var entity = await _context.Appointments.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
        }

        if (!user.IsAdmin && !(user.IsVeteriner && user.VeterinaryId == entity.VeterinaryId))
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Bu randevuyu onaylama yetkiniz yok.");
        }

        if (entity.Status != AppointmentStatus.Bekliyor)
        {
            return ServiceResult<AppointmentDto>.Fail(400, "Sadece bekleyen randevular onaylanabilir.");
        }

        entity.Status = AppointmentStatus.Onaylandi;
        await _context.SaveChangesAsync();

        var updated = await BuildBaseQuery().FirstAsync(a => a.Id == id);
        return ServiceResult<AppointmentDto>.Ok(MapToDto(updated));
    }

    public async Task<ServiceResult<AppointmentDto>> RejectAsync(int id, UserAccessContext user)
    {
        var entity = await _context.Appointments.FindAsync(id);
        if (entity is null)
        {
            return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
        }

        if (!user.IsAdmin && !(user.IsVeteriner && user.VeterinaryId == entity.VeterinaryId))
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Bu randevuyu reddetme yetkiniz yok.");
        }

        if (entity.Status is AppointmentStatus.Tamamlandi or AppointmentStatus.IptalEdildi)
        {
            return ServiceResult<AppointmentDto>.Fail(400, "Tamamlanmış veya iptal edilmiş randevu reddedilemez.");
        }

        entity.Status = AppointmentStatus.Reddedildi;
        await _context.SaveChangesAsync();

        var updated = await BuildBaseQuery().FirstAsync(a => a.Id == id);
        return ServiceResult<AppointmentDto>.Ok(MapToDto(updated));
    }

    public async Task<ServiceResult<AppointmentDto>> CancelAsync(int id, UserAccessContext user)
    {
        var entity = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (entity is null)
        {
            return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
        }

        if (!user.IsAdmin && entity.Pet.OwnerId != user.UserId)
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Sadece kendi randevularınızı iptal edebilirsiniz.");
        }

        if (entity.Status is AppointmentStatus.Tamamlandi or AppointmentStatus.Reddedildi or AppointmentStatus.IptalEdildi)
        {
            return ServiceResult<AppointmentDto>.Fail(400, "Bu durumdaki bir randevu iptal edilemez.");
        }

        entity.Status = AppointmentStatus.IptalEdildi;
        await _context.SaveChangesAsync();

        var updated = await BuildBaseQuery().FirstAsync(a => a.Id == id);
        return ServiceResult<AppointmentDto>.Ok(MapToDto(updated));
    }

    public async Task<ServiceResult<AppointmentDto>> CompleteWithNoteAsync(int id, ExaminationNoteCreateDto noteDto, UserAccessContext user)
    {
        var entity = await _context.Appointments
            .Include(a => a.ExaminationNote)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (entity is null)
        {
            return ServiceResult<AppointmentDto>.Fail(404, "Randevu bulunamadı.");
        }

        if (!user.IsAdmin && !(user.IsVeteriner && user.VeterinaryId == entity.VeterinaryId))
        {
            return ServiceResult<AppointmentDto>.Fail(403, "Bu randevuya muayene notu ekleme yetkiniz yok.");
        }

        if (entity.Status is AppointmentStatus.Reddedildi or AppointmentStatus.IptalEdildi)
        {
            return ServiceResult<AppointmentDto>.Fail(400, "Reddedilmiş veya iptal edilmiş randevu tamamlanamaz.");
        }

        entity.Status = AppointmentStatus.Tamamlandi;

        if (entity.ExaminationNote is null)
        {
            _context.ExaminationNotes.Add(new ExaminationNote
            {
                AppointmentId = entity.Id,
                Diagnosis = noteDto.Diagnosis.Trim(),
                Treatment = noteDto.Treatment?.Trim(),
                Prescription = noteDto.Prescription?.Trim(),
                Notes = noteDto.Notes?.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            entity.ExaminationNote.Diagnosis = noteDto.Diagnosis.Trim();
            entity.ExaminationNote.Treatment = noteDto.Treatment?.Trim();
            entity.ExaminationNote.Prescription = noteDto.Prescription?.Trim();
            entity.ExaminationNote.Notes = noteDto.Notes?.Trim();
        }

        await _context.SaveChangesAsync();

        var updated = await BuildBaseQuery().FirstAsync(a => a.Id == id);
        return ServiceResult<AppointmentDto>.Ok(MapToDto(updated));
    }

    private async Task<ServiceResult<(int ClinicId, TimeSpan EndTime)>> ValidateBookingAsync(
        AppointmentCreateDto dto,
        UserAccessContext user,
        int? excludeAppointmentId,
        bool allowPastDateForAdmin = false)
    {
        var pet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == dto.PetId);
        if (pet is null)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(404, "Seçilen evcil hayvan bulunamadı.");
        }

        if (!user.IsAdmin && pet.OwnerId != user.UserId)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(403, "Sadece kendi evcil hayvanlarınız için randevu oluşturabilirsiniz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == dto.ServiceId && s.IsActive);

        if (service is null)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(404, "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinaryServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == dto.VeterinaryId && v.IsActive);

        if (vet is null)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(404, "Seçilen veteriner bulunamadı veya aktif değil.");
        }

        if (!vet.VeterinaryServices.Any(vs => vs.ServiceId == service.Id))
        {
            return ServiceResult<(int, TimeSpan)>.Fail(400, "Seçilen veteriner bu hizmeti vermemektedir.");
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (!allowPastDateForAdmin && dto.AppointmentDate < today)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(400, "Geçmiş bir tarihe randevu oluşturulamaz.");
        }

        var endTime = dto.StartTime + TimeSpan.FromMinutes(service.DurationMinutes);

        if (dto.StartTime < service.Clinic.OpeningTime || endTime > service.Clinic.ClosingTime)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(400,
                $"Randevu saati klinik çalışma saatleri ({service.Clinic.OpeningTime:hh\\:mm} - {service.Clinic.ClosingTime:hh\\:mm}) içinde olmalıdır.");
        }

        var fitsAvailability = vet.Availabilities.Any(a =>
            a.DayOfWeek == dto.AppointmentDate.DayOfWeek &&
            dto.StartTime >= a.StartTime &&
            endTime <= a.EndTime);

        if (!fitsAvailability)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(400, "Seçilen veteriner bu gün ve saat aralığında müsait değildir.");
        }

        var sameDayAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinaryId == dto.VeterinaryId &&
                        a.AppointmentDate == dto.AppointmentDate &&
                        (a.Status == AppointmentStatus.Bekliyor ||
                         a.Status == AppointmentStatus.Onaylandi ||
                         a.Status == AppointmentStatus.Tamamlandi) &&
                        (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync();

        var hasConflict = sameDayAppointments.Any(existing =>
            dto.StartTime < existing.EndTime && endTime > existing.StartTime);

        if (hasConflict)
        {
            return ServiceResult<(int, TimeSpan)>.Fail(409,
                $"Seçilen saat aralığı ({dto.StartTime:hh\\:mm} - {endTime:hh\\:mm}) veterinerin başka bir randevusu ile çakışmaktadır.");
        }

        return ServiceResult<(int, TimeSpan)>.Ok((service.ClinicId, endTime));
    }

    private IQueryable<Appointment> BuildBaseQuery() =>
        _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Veterinary)
            .Include(a => a.Service)
            .Include(a => a.ExaminationNote);

    private static bool CanAccessAppointment(Appointment a, UserAccessContext user) =>
        user.IsAdmin ||
        (user.IsVeteriner && user.VeterinaryId == a.VeterinaryId) ||
        a.Pet.OwnerId == user.UserId;

    private static AppointmentDto MapToDto(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        PetSpecies = a.Pet?.Species ?? string.Empty,
        OwnerId = a.Pet?.OwnerId ?? string.Empty,
        OwnerName = a.Pet?.Owner?.FullName ?? string.Empty,
        VeterinaryId = a.VeterinaryId,
        VeterinaryName = a.Veterinary?.FullName ?? string.Empty,
        ServiceId = a.ServiceId,
        ServiceName = a.Service?.Name ?? string.Empty,
        ServiceDurationMinutes = a.Service?.DurationMinutes ?? 0,
        ServicePrice = a.Service?.Price ?? 0m,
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
    };
}
