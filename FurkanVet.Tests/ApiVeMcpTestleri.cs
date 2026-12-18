using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FurkanVet.Data;
using FurkanVet.DTOs;

namespace FurkanVet.Tests;

public class ApiVeMcpTestleri
{
    private static DateOnly GetNextTuesday()
    {
        var d = DateOnly.FromDateTime(DateTime.Today.AddDays(10));
        while (d.DayOfWeek != DayOfWeek.Tuesday)
        {
            d = d.AddDays(1);
        }
        return d;
    }

    [Fact]
    public async Task ProtectedEndpoints_RequireAuthentication()
    {
        using var factory = new TestFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        var appts = await client.GetAsync("/api/appointments");
        Assert.Equal(HttpStatusCode.Unauthorized, appts.StatusCode);

        var vaccines = await client.GetAsync("/api/pets/1/vaccines");
        Assert.Equal(HttpStatusCode.Unauthorized, vaccines.StatusCode);

        var mcp = await client.PostAsync("/mcp", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, mcp.StatusCode);
    }

    [Fact]
    public async Task PublicAndAuthenticatedRestApi_WorksWithProperStatusCodes()
    {
        using var factory = new TestFactory();
        using var anonClient = factory.CreateClient();

        var servicesResp = await anonClient.GetAsync("/api/services");
        Assert.Equal(HttpStatusCode.OK, servicesResp.StatusCode);
        var services = await servicesResp.Content.ReadFromJsonAsync<List<ServiceDto>>();
        Assert.NotNull(services);
        Assert.NotEmpty(services);

        var vetsResp = await anonClient.GetAsync("/api/veterinarians?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, vetsResp.StatusCode);
        var vets = await vetsResp.Content.ReadFromJsonAsync<PagedResultDto<VeterinaryDto>>();
        Assert.NotNull(vets);
        Assert.True(vets.TotalCount >= 3);

        var tuesday = GetNextTuesday();
        var availResp = await anonClient.GetAsync($"/api/appointments/available?serviceId={services[0].Id}&date={tuesday:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, availResp.StatusCode);

        using var authClient = await factory.CreateBearerClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");
        int ahmetPetId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ahmet = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
            ahmetPetId = (await db.Pets.FirstAsync(p => p.OwnerId == ahmet.Id)).Id;
        }

        var petVaccinesResp = await authClient.GetAsync($"/api/pets/{ahmetPetId}/vaccines");
        Assert.Equal(HttpStatusCode.OK, petVaccinesResp.StatusCode);
        var schedule = await petVaccinesResp.Content.ReadFromJsonAsync<PetVaccineScheduleDto>();
        Assert.NotNull(schedule);
        Assert.NotEmpty(schedule.History);
    }

    [Fact]
    public async Task McpTools_ListAndExecuteAllThreeTools_AndPersistAppointment()
    {
        using var factory = new TestFactory();
        using var client = await factory.CreateBearerClientAsync("ahmet.yilmaz@furkanvet.com", "Uye123!");
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        // 1. tools/list
        var listResp = await SendMcpRequestAsync(client, new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/list",
            @params = new { }
        });
        Assert.Contains("uygun_saatler", listResp);
        Assert.Contains("asi_takvimi", listResp);
        Assert.Contains("randevu_olustur", listResp);

        // 2. asi_takvimi - belirsizlik (iki adet "Pamuk")
        var pamukResp = await SendMcpRequestAsync(client, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/call",
            @params = new { name = "asi_takvimi", arguments = new { hayvanAdi = "Pamuk" } }
        });
        Assert.Contains("belirsizlik", pamukResp);
        Assert.Contains("true", pamukResp);

        // 3. asi_takvimi - tekil ("Karabaş")
        var karabasResp = await SendMcpRequestAsync(client, new
        {
            jsonrpc = "2.0",
            id = 3,
            method = "tools/call",
            @params = new { name = "asi_takvimi", arguments = new { hayvanAdi = "Karabaş" } }
        });
        Assert.Contains("Kuduz", karabasResp);

        // 4. uygun_saatler & randevu_olustur (veritabanına gerçek kayıt)
        int serviceId, vetId, petId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var ahmet = await db.Users.FirstAsync(u => u.Email == "ahmet.yilmaz@furkanvet.com");
            petId = (await db.Pets.FirstAsync(p => p.OwnerId == ahmet.Id && p.Name == "Karabaş")).Id;
            var svc = await db.Services.FirstAsync(s => s.Name == "Genel Muayene");
            serviceId = svc.Id;
            vetId = (await db.Veterinarians.FirstAsync(v => v.VeterinaryServices.Any(vs => vs.ServiceId == svc.Id))).Id;
        }

        var date = GetNextTuesday().ToString("yyyy-MM-dd");
        var slotsResp = await SendMcpRequestAsync(client, new
        {
            jsonrpc = "2.0",
            id = 4,
            method = "tools/call",
            @params = new { name = "uygun_saatler", arguments = new { hizmetId = serviceId, tarih = date } }
        });
        Assert.Contains("09:00", slotsResp);

        var bookResp = await SendMcpRequestAsync(client, new
        {
            jsonrpc = "2.0",
            id = 5,
            method = "tools/call",
            @params = new
            {
                name = "randevu_olustur",
                arguments = new
                {
                    hayvanId = petId,
                    hizmetId = serviceId,
                    veterinerId = vetId,
                    tarih = date,
                    saat = "15:00",
                    notlar = "MCP ile oluşturuldu"
                }
            }
        });
        Assert.Contains("Randevu başarıyla oluşturuldu", bookResp);

        // Veritabanında gerçekten yazıldığını doğrula
        using (var verifyScope = factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
            var exists = await db.Appointments.AnyAsync(a =>
                a.PetId == petId &&
                a.VeterinaryId == vetId &&
                a.Notes == "MCP ile oluşturuldu");
            Assert.True(exists);
        }
    }

    private static async Task<string> SendMcpRequestAsync(HttpClient client, object rpcPayload)
    {
        var json = JsonSerializer.Serialize(rpcPayload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/mcp", content);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"MCP isteği başarısız ({resp.StatusCode}): {body}");

        // SSE data satırını JSON olarak çözerek kaçırılmış Unicode karakterleri okunur hale getir
        var dataLine = body.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault(l => l.StartsWith("data:", StringComparison.Ordinal));
        var payloadJson = dataLine is not null ? dataLine["data:".Length..].Trim() : body;

        using var doc = JsonDocument.Parse(payloadJson);
        if (doc.RootElement.TryGetProperty("result", out var resultEl) &&
            resultEl.TryGetProperty("content", out var contentEl) &&
            contentEl.ValueKind == JsonValueKind.Array &&
            contentEl.GetArrayLength() > 0 &&
            contentEl[0].TryGetProperty("text", out var textEl))
        {
            return textEl.GetString() ?? payloadJson;
        }

        return payloadJson;
    }
}
