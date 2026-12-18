using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FurkanVet.Data;
using FurkanVet.DTOs;
using FurkanVet.Models.Enums;
using FurkanVet.Services.Interfaces;

namespace FurkanVet.Tests;

public class YetkiTestleri
{
    [Fact]
    public async Task MemberCannotAccessOtherMembersPetOrVaccines()
    {
        using var factory = new TestFactory();
        int elifPetId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var elif = await db.Users.FirstAsync(u => u.Email == "elif.demir@furkanvet.com");
            elifPetId = (await db.Pets.FirstAsync(p => p.OwnerId == elif.Id)).Id;
        }

        // Ahmet olarak giriş yap (Cookie + Bearer)
        using var cookieClient = await factory.CreateCookieClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");
        var petDetailsResp = await cookieClient.GetAsync($"/Pets/Details/{elifPetId}");
        Assert.Equal(HttpStatusCode.Redirect, petDetailsResp.StatusCode);
        Assert.Contains("AccessDenied", petDetailsResp.Headers.Location?.ToString() ?? "");

        var adminResp = await cookieClient.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, adminResp.StatusCode);
        Assert.Contains("AccessDenied", adminResp.Headers.Location?.ToString() ?? "");

        using var apiClient = await factory.CreateBearerClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");
        var vaccineApiResp = await apiClient.GetAsync($"/api/pets/{elifPetId}/vaccines");
        Assert.Equal(HttpStatusCode.Forbidden, vaccineApiResp.StatusCode);
    }

    [Fact]
    public async Task OnlyAssignedVeterinaryOrAdminCanApproveAndCompleteAppointment()
    {
        using var factory = new TestFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var apptService = scope.ServiceProvider.GetRequiredService<IRandevuService>();

        var pending = await db.Appointments.FirstAsync(a => a.Status == AppointmentStatus.Bekliyor);
        var assignedVet = await db.Veterinarians.FirstAsync(v => v.Id == pending.VeterinaryId);
        var otherVet = await db.Veterinarians.FirstAsync(v => v.Id != pending.VeterinaryId);
        var member = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");

        // Üye onaylayamaz -> 403
        var memberCtx = new UserAccessContext { UserId = member.Id, IsUye = true };
        var memberApprove = await apptService.ApproveAsync(pending.Id, memberCtx);
        Assert.Equal(403, memberApprove.StatusCode);

        // Başka veteriner onaylayamaz -> 403
        var otherVetCtx = new UserAccessContext { UserId = otherVet.UserId!, IsVeteriner = true, VeterinaryId = otherVet.Id };
        var otherApprove = await apptService.ApproveAsync(pending.Id, otherVetCtx);
        Assert.Equal(403, otherApprove.StatusCode);

        // Kendi veterineri onaylar ve muayene notu ile tamamlar -> 200
        var assignedCtx = new UserAccessContext { UserId = assignedVet.UserId!, IsVeteriner = true, VeterinaryId = assignedVet.Id };
        var okApprove = await apptService.ApproveAsync(pending.Id, assignedCtx);
        Assert.True(okApprove.Succeeded);
        Assert.Equal(AppointmentStatus.Onaylandi, okApprove.Data!.Status);

        var okComplete = await apptService.CompleteWithNoteAsync(pending.Id, new ExaminationNoteCreateDto
        {
            Diagnosis = "Aşı sonrası genel kontrol normal.",
            Treatment = "Ek tedavi gerekmiyor."
        }, assignedCtx);
        Assert.True(okComplete.Succeeded);
        Assert.Equal(AppointmentStatus.Tamamlandi, okComplete.Data!.Status);
        Assert.NotNull(okComplete.Data.ExaminationNote);
    }
}
