using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Guvenlik;

/// <summary>"Authorization: Bearer vk_..." başlığını doğrular ve anahtarın sahibini oturum açmış sayar.</summary>
public class ErisimAnahtariHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    AnahtarServisi anahtarlar, IUserClaimsPrincipalFactory<Kullanici> claimsFactory)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Sema = "ErisimAnahtari";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var baslik = Request.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.NoResult();

        var kullanici = await anahtarlar.SahibiniBulAsync(baslik["Bearer ".Length..].Trim());
        if (kullanici is null) return AuthenticateResult.Fail("Anahtar geçersiz veya süresi dolmuş.");

        var principal = await claimsFactory.CreateAsync(kullanici); // roller de claim olarak eklenir
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Sema));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
