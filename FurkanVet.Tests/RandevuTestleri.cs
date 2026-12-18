using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Tests;

public class RandevuTestleri
{
    private static DateOnly GetFutureMonday()
    {
        var d = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
        while (d.DayOfWeek != DayOfWeek.Monday)
        {
            d = d.AddDays(1);
        }
        return d;
    }

    [Fact]
    public async Task DurationOverlap_ReturnsConflict_AndBackToBackSucceeds()
    {
        using var factory = new TestFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IRandevuService>();

        var member = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
        var pet = await db.Pets.FirstAsync(p => p.OwnerId == member.Id);
        // 45 dk'lık Diş Bakımı (Vet 2 - Mehmet Kaya tarafından veriliyor)
        var dentalService = await db.Services.FirstAsync(s => s.DurationMinutes == 45);
        var vet = await db.Veterinarians
            .FirstAsync(v => v.VeterinaryServices.Any(vs => vs.ServiceId == dentalService.Id));

        var userCtx = new UserAccessContext { UserId = member.Id, Email = member.Email!, IsUye = true };
        var date = GetFutureMonday();

        // 14:00 - 14:45 ilk randevu -> 201
        var first = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = dentalService.Id,
            VeterinaryId = vet.Id,
            AppointmentDate = date,
            StartTime = new TimeSpan(14, 0, 0)
        }, userCtx);
        Assert.True(first.Succeeded);
        Assert.Equal(201, first.StatusCode);

        // 14:30 çakışmalı randevu -> 409 Conflict
        var conflict = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = dentalService.Id,
            VeterinaryId = vet.Id,
            AppointmentDate = date,
            StartTime = new TimeSpan(14, 30, 0)
        }, userCtx);
        Assert.False(conflict.Succeeded);
        Assert.Equal(409, conflict.StatusCode);

        // 14:45 arka arkaya randevu -> 201 Created
        var backToBack = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = dentalService.Id,
            VeterinaryId = vet.Id,
            AppointmentDate = date,
            StartTime = new TimeSpan(14, 45, 0)
        }, userCtx);
        Assert.True(backToBack.Succeeded);
        Assert.Equal(201, backToBack.StatusCode);
    }

    [Fact]
    public async Task CancelledAndRejectedAppointments_DoNotBlockTimeSlot()
    {
        using var factory = new TestFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IRandevuService>();

        var member = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
        var pet = await db.Pets.FirstAsync(p => p.OwnerId == member.Id);
        var svc = await db.Services.FirstAsync(s => s.Name == "Genel Muayene");
        var vet = await db.Veterinarians.FirstAsync(v => v.VeterinaryServices.Any(vs => vs.ServiceId == svc.Id));

        var userCtx = new UserAccessContext { UserId = member.Id, Email = member.Email!, IsUye = true };
        var date = GetFutureMonday().AddDays(1); // Salı

        var created = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = svc.Id,
            VeterinaryId = vet.Id,
            AppointmentDate = date,
            StartTime = new TimeSpan(10, 0, 0)
        }, userCtx);
        Assert.True(created.Succeeded);

        // İptal et
        var cancel = await service.CancelAsync(created.Data!.Id, userCtx);
        Assert.True(cancel.Succeeded);
        Assert.Equal(AppointmentStatus.IptalEdildi, cancel.Data!.Status);

        // Aynı saat tekrar alınabilmeli
        var rebook = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = svc.Id,
            VeterinaryId = vet.Id,
            AppointmentDate = date,
            StartTime = new TimeSpan(10, 0, 0)
        }, userCtx);
        Assert.True(rebook.Succeeded);
    }

    [Fact]
    public async Task ConcurrentBooking_OnlyOneSucceeds()
    {
        using var factory = new TestFactory();
        using var initScope = factory.Services.CreateScope();
        var db = initScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var member = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
        var pet = await db.Pets.FirstAsync(p => p.OwnerId == member.Id);
        var svc = await db.Services.FirstAsync(s => s.Name == "Genel Muayene");
        var vet = await db.Veterinarians.FirstAsync(v => v.VeterinaryServices.Any(vs => vs.ServiceId == svc.Id));
        var date = GetFutureMonday().AddDays(2); // Çarşamba

        var tasks = Enumerable.Range(0, 4).Select(async _ =>
        {
            using var s = factory.Services.CreateScope();
            var apptService = s.ServiceProvider.GetRequiredService<IRandevuService>();
            var ctx = new UserAccessContext { UserId = member.Id, Email = member.Email!, IsUye = true };
            return await apptService.CreateAsync(new AppointmentCreateDto
            {
                PetId = pet.Id,
                ServiceId = svc.Id,
                VeterinaryId = vet.Id,
                AppointmentDate = date,
                StartTime = new TimeSpan(11, 0, 0)
            }, ctx);
        });

        var results = await Task.WhenAll(tasks);
        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.Equal(3, results.Count(r => !r.Succeeded && r.StatusCode == 409));
    }

    [Fact]
    public async Task InvalidAvailabilityOrUnsupportedService_Returns400()
    {
        using var factory = new TestFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IRandevuService>();

        var member = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
        var pet = await db.Pets.FirstAsync(p => p.OwnerId == member.Id);
        var dental = await db.Services.FirstAsync(s => s.Name == "Diş Bakımı ve Temizlik");
        // Ayşe Demir diş bakımı vermiyor
        var ayse = await db.Veterinarians.FirstAsync(v => v.Email == "ayse.demir@furkanvet.com");
        var userCtx = new UserAccessContext { UserId = member.Id, Email = member.Email!, IsUye = true };

        var wrongService = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = dental.Id,
            VeterinaryId = ayse.Id,
            AppointmentDate = GetFutureMonday(),
            StartTime = new TimeSpan(10, 0, 0)
        }, userCtx);
        Assert.False(wrongService.Succeeded);
        Assert.Equal(400, wrongService.StatusCode);

        // Pazar günü müsait değil
        var sunday = GetFutureMonday().AddDays(-1);
        var genel = await db.Services.FirstAsync(s => s.Name == "Genel Muayene");
        var closedDay = await service.CreateAsync(new AppointmentCreateDto
        {
            PetId = pet.Id,
            ServiceId = genel.Id,
            VeterinaryId = ayse.Id,
            AppointmentDate = sunday,
            StartTime = new TimeSpan(10, 0, 0)
        }, userCtx);
        Assert.False(closedDay.Succeeded);
        Assert.Equal(400, closedDay.StatusCode);
    }
}
