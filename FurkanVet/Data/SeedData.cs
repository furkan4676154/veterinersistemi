using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FurkanVet.Models;
using FurkanVet.Models.Entities;
using FurkanVet.Models.Enums;

namespace FurkanVet.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync();

        foreach (var role in Roller.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Admin hesabını oluştur
        var studentNumber = config["AdminSettings:StudentNumber"] ?? "b241210083";
        var domain = config["AdminSettings:Domain"] ?? "sakarya.edu.tr";
        var adminPassword = config["AdminSettings:DefaultPassword"] ?? "sau";
        var adminEmail = $"{studentNumber}@{domain}";

        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Sistem Yöneticisi",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, Roller.Admin);
            }
        }

        // Klinik ve temel veriler zaten eklendiyse tekrar ekleme
        if (await context.Clinics.AnyAsync())
        {
            return;
        }

        var clinic = new Clinic
        {
            Name = "FurkanVet Veteriner Kliniği",
            Address = "Serdivan, Sakarya",
            Phone = "0264 555 01 01",
            OpeningTime = new TimeSpan(9, 0, 0),
            ClosingTime = new TimeSpan(18, 0, 0)
        };
        context.Clinics.Add(clinic);
        await context.SaveChangesAsync();

        var services = new List<Service>
        {
            new() { Name = "Genel Muayene", Description = "Detaylı fiziksel muayene ve genel sağlık değerlendirmesi.", DurationMinutes = 30, Price = 650m, ClinicId = clinic.Id, IsActive = true },
            new() { Name = "Aşı Uygulaması", Description = "Karma, kuduz ve koruyucu aşı uygulamaları.", DurationMinutes = 20, Price = 450m, ClinicId = clinic.Id, IsActive = true },
            new() { Name = "Diş Bakımı ve Temizlik", Description = "Ağız sağlığı kontrolü ve diş taşı temizliği.", DurationMinutes = 45, Price = 1200m, ClinicId = clinic.Id, IsActive = true },
            new() { Name = "Cerrahi Kontrol", Description = "Operasyon öncesi değerlendirme ve dikiş kontrolü.", DurationMinutes = 45, Price = 900m, ClinicId = clinic.Id, IsActive = true },
            new() { Name = "Parazit Uygulaması", Description = "İç ve dış parazit koruyucu tedavisi.", DurationMinutes = 20, Price = 400m, ClinicId = clinic.Id, IsActive = true },
            new() { Name = "Kan Tahlili ve Laboratuvar", Description = "Hemogram ve biyokimya laboratuvar incelemesi.", DurationMinutes = 30, Price = 800m, ClinicId = clinic.Id, IsActive = true }
        };
        context.Services.AddRange(services);
        await context.SaveChangesAsync();

        // Veteriner hesapları ve kayıtları
        var vetSpecs = new[]
        {
            new { FullName = "Vet. Hek. Dr. Ayşe Demir", Specialty = "Dahiliye ve Koruyucu Hekimlik", Email = "ayse.demir@furkanvet.com", Phone = "0532 100 10 01", ServiceIndexes = new[] { 0, 1, 4, 5 } },
            new { FullName = "Vet. Hek. Mehmet Kaya", Specialty = "Cerrahi ve Diş Hekimliği", Email = "mehmet.kaya@furkanvet.com", Phone = "0532 100 10 02", ServiceIndexes = new[] { 0, 2, 3 } },
            new { FullName = "Vet. Hek. Zeynep Aksoy", Specialty = "Aşı ve Laboratuvar Uzmanı", Email = "zeynep.aksoy@furkanvet.com", Phone = "0532 100 10 03", ServiceIndexes = new[] { 0, 1, 4, 5 } }
        };

        var vets = new List<Veterinary>();
        foreach (var spec in vetSpecs)
        {
            var vetUser = await userManager.FindByEmailAsync(spec.Email);
            if (vetUser is null)
            {
                vetUser = new ApplicationUser
                {
                    UserName = spec.Email,
                    Email = spec.Email,
                    FullName = spec.FullName,
                    PhoneNumber = spec.Phone,
                    EmailConfirmed = true
                };
                var res = await userManager.CreateAsync(vetUser, "Vet123!");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(vetUser, Roller.Veteriner);
                }
            }

            var vet = new Veterinary
            {
                FullName = spec.FullName,
                Specialty = spec.Specialty,
                Email = spec.Email,
                Phone = spec.Phone,
                ClinicId = clinic.Id,
                UserId = vetUser.Id,
                IsActive = true
            };
            context.Veterinarians.Add(vet);
            await context.SaveChangesAsync();

            foreach (var idx in spec.ServiceIndexes)
            {
                context.VeterinaryServices.Add(new VeterinaryService
                {
                    VeterinaryId = vet.Id,
                    ServiceId = services[idx].Id
                });
            }

            // Pazartesi - Cumartesi müsaitlik saatleri
            var workDays = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
            };
            foreach (var day in workDays)
            {
                context.VeterinaryAvailabilities.Add(new VeterinaryAvailability
                {
                    VeterinaryId = vet.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = day == DayOfWeek.Saturday ? new TimeSpan(14, 0, 0) : new TimeSpan(17, 30, 0)
                });
            }

            vets.Add(vet);
        }
        await context.SaveChangesAsync();

        // Üye hesapları
        var member1 = await EnsureMemberAsync(userManager, "ahmet.yilmaz@furkanvet.com", "Ahmet Yılmaz", "0533 200 20 01");
        var member2 = await EnsureMemberAsync(userManager, "elif.demir@furkanvet.com", "Elif Demir", "0533 200 20 02");

        var today = DateOnly.FromDateTime(DateTime.Today);

        var pets = new List<Pet>
        {
            new() { Name = "Pamuk", Species = "Kedi", Breed = "Van Kedisi", Gender = "Dişi", BirthDate = today.AddYears(-3), WeightKg = 4.2m, Notes = "Sakin mizaçlı.", OwnerId = member1.Id },
            new() { Name = "Pamuk", Species = "Köpek", Breed = "Maltipoo", Gender = "Erkek", BirthDate = today.AddYears(-2), WeightKg = 5.5m, Notes = "Tavuk alerjisi mevcut.", OwnerId = member1.Id },
            new() { Name = "Karabaş", Species = "Köpek", Breed = "Golden Retriever", Gender = "Erkek", BirthDate = today.AddYears(-4), WeightKg = 29.5m, Notes = "Düzenli yürüyüş yapıyor.", OwnerId = member1.Id },
            new() { Name = "Boncuk", Species = "Kedi", Breed = "Tekir", Gender = "Dişi", BirthDate = today.AddYears(-1).AddMonths(-6), WeightKg = 3.8m, Notes = "Ev kedisi.", OwnerId = member2.Id },
            new() { Name = "Paşa", Species = "Köpek", Breed = "Pomeranian", Gender = "Erkek", BirthDate = today.AddYears(-3), WeightKg = 3.2m, Notes = "Diş bakımına hassas.", OwnerId = member2.Id }
        };
        context.Pets.AddRange(pets);
        await context.SaveChangesAsync();

        var vaccines = new List<VaccineRecord>
        {
            new() { PetId = pets[0].Id, VeterinaryId = vets[0].Id, VaccineName = "Kuduz Aşısı", AppliedDate = today.AddMonths(-11).AddDays(-15), NextDueDate = today.AddDays(15), Notes = "Yıllık tekrar dozu yaklaşıyor." },
            new() { PetId = pets[0].Id, VeterinaryId = vets[2].Id, VaccineName = "Karma Aşı", AppliedDate = today.AddMonths(-6), NextDueDate = today.AddMonths(6), Notes = "Sorunsuz uygulandı." },
            new() { PetId = pets[1].Id, VeterinaryId = vets[0].Id, VaccineName = "Karma Aşı (Köpek)", AppliedDate = today.AddMonths(-13), NextDueDate = today.AddDays(-10), Notes = "Tekrar dozu gecikmiş." },
            new() { PetId = pets[2].Id, VeterinaryId = vets[2].Id, VaccineName = "Kuduz Aşısı", AppliedDate = today.AddMonths(-11).AddDays(-20), NextDueDate = today.AddDays(10), Notes = "Yıllık kontrol ile birlikte yapılacak." },
            new() { PetId = pets[3].Id, VeterinaryId = vets[2].Id, VaccineName = "Lösemi Aşısı", AppliedDate = today.AddMonths(-4), NextDueDate = today.AddMonths(8), Notes = "İlk doz tamamlandı." },
            new() { PetId = pets[4].Id, VeterinaryId = vets[0].Id, VaccineName = "İç-Dış Parazit", AppliedDate = today.AddMonths(-2).AddDays(-20), NextDueDate = today.AddDays(10), Notes = "3 aylık koruma." }
        };
        context.VaccineRecords.AddRange(vaccines);
        await context.SaveChangesAsync();

        var nextWeekday = GetNextWeekday(today.AddDays(1));
        var pastWeekday = GetPreviousWeekday(today.AddDays(-3));

        var appointments = new List<Appointment>
        {
            new()
            {
                ClinicId = clinic.Id,
                PetId = pets[0].Id,
                VeterinaryId = vets[0].Id,
                ServiceId = services[0].Id,
                AppointmentDate = pastWeekday,
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(10, 30, 0),
                Status = AppointmentStatus.Tamamlandi,
                Notes = "Rutin yıllık kontrol."
            },
            new()
            {
                ClinicId = clinic.Id,
                PetId = pets[2].Id,
                VeterinaryId = vets[0].Id,
                ServiceId = services[1].Id,
                AppointmentDate = nextWeekday,
                StartTime = new TimeSpan(11, 0, 0),
                EndTime = new TimeSpan(11, 20, 0),
                Status = AppointmentStatus.Bekliyor,
                Notes = "Kuduz aşısı tekrar dozu."
            },
            new()
            {
                ClinicId = clinic.Id,
                PetId = pets[4].Id,
                VeterinaryId = vets[1].Id,
                ServiceId = services[2].Id,
                AppointmentDate = nextWeekday,
                StartTime = new TimeSpan(14, 0, 0),
                EndTime = new TimeSpan(14, 45, 0),
                Status = AppointmentStatus.Onaylandi,
                Notes = "Diş taşı temizliği."
            },
            new()
            {
                ClinicId = clinic.Id,
                PetId = pets[3].Id,
                VeterinaryId = vets[2].Id,
                ServiceId = services[4].Id,
                AppointmentDate = nextWeekday.AddDays(1).DayOfWeek == DayOfWeek.Sunday ? nextWeekday.AddDays(2) : nextWeekday.AddDays(1),
                StartTime = new TimeSpan(10, 30, 0),
                EndTime = new TimeSpan(10, 50, 0),
                Status = AppointmentStatus.Bekliyor,
                Notes = "Parazit kontrolü."
            }
        };
        context.Appointments.AddRange(appointments);
        await context.SaveChangesAsync();

        context.ExaminationNotes.Add(new ExaminationNote
        {
            AppointmentId = appointments[0].Id,
            Diagnosis = "Genel sağlık durumu iyi, hafif tüy dökülmesi mevcut.",
            Treatment = "Omega-3 destekli beslenme önerildi.",
            Prescription = "Vitamin Desteği 1x1 (15 gün)",
            Notes = "15 gün sonraki kuduz aşısı randevusu planlanmalı."
        });
        await context.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureMemberAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string phone)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            return user;
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phone,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(user, "Uye123!");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, Roller.Uye);
        }
        return user;
    }

    private static DateOnly GetNextWeekday(DateOnly date)
    {
        while (date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(1);
        }
        return date;
    }

    private static DateOnly GetPreviousWeekday(DateOnly date)
    {
        while (date.DayOfWeek == DayOfWeek.Sunday)
        {
            date = date.AddDays(-1);
        }
        return date;
    }
}
