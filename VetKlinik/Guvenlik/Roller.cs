using System.Security.Claims;

namespace VetKlinik.Guvenlik;

public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}

/// <summary>
/// İşlemi yapan kişi. MVC, REST ve MCP katmanları servislere bunu verir;
/// "kim neyi görebilir" kararı böylece yalnızca servislerde alınır.
/// </summary>
public record IstekSahibi(string Id, bool Admin, bool Veteriner)
{
    public static IstekSahibi Olustur(ClaimsPrincipal user) => new(
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Oturum bulunamadı."),
        user.IsInRole(Roller.Admin),
        user.IsInRole(Roller.Veteriner));
}
