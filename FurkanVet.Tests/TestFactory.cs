using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FurkanVet.DTOs;

namespace FurkanVet.Tests;

public class TestFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath;

    public TestFactory()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"furkanvet_test_{Guid.NewGuid():N}.db");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}"
            });
        });
    }

    public async Task<string> GetJwtTokenAsync(string email, string password)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        return dto!.Token;
    }

    public async Task<HttpClient> CreateBearerClientAsync(string email, string password)
    {
        var token = await GetJwtTokenAsync(email, password);
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<HttpClient> CreateCookieClientAsync(string email, string password)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        var loginPage = await client.GetAsync("/Account/Login");
        loginPage.EnsureSuccessStatusCode();
        var html = await loginPage.Content.ReadAsStringAsync();
        var token = ExtractAntiForgeryToken(html);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = email,
            ["Password"] = password
        });

        var postResponse = await client.PostAsync("/Account/Login", form);
        Assert.Equal(System.Net.HttpStatusCode.Redirect, postResponse.StatusCode);
        return client;
    }

    public static string ExtractAntiForgeryToken(string html)
    {
        const string marker = "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"";
        var idx = html.IndexOf(marker, StringComparison.Ordinal);
        if (idx < 0)
        {
            const string altMarker = "name=\"__RequestVerificationToken\"";
            idx = html.IndexOf(altMarker, StringComparison.Ordinal);
            Assert.True(idx >= 0, "Anti-forgery token bulunamadı.");
            var valIdx = html.IndexOf("value=\"", idx, StringComparison.Ordinal);
            Assert.True(valIdx >= 0, "Anti-forgery value bulunamadı.");
            valIdx += "value=\"".Length;
            var endAlt = html.IndexOf('"', valIdx);
            return html[valIdx..endAlt];
        }

        var start = idx + marker.Length;
        var end = html.IndexOf('"', start);
        return html[start..end];
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            try
            {
                if (File.Exists(_dbPath))
                {
                    File.Delete(_dbPath);
                }
            }
            catch
            {
                // SQLite kilidi henüz serbest kalmadıysa geç
            }
        }
    }
}
