using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[ApiController] // doğrulama hatasında otomatik 400 döndürür
[Produces("application/json")]
public abstract class ApiTemeli : ControllerBase
{
    /// <summary>Korunan uçlar hem site çerezini hem de "Bearer vk_..." anahtarını kabul eder.</summary>
    protected const string Semalar = "Identity.Application," + ErisimAnahtariHandler.Sema;

    protected IstekSahibi Kim => IstekSahibi.Olustur(User);

    protected ObjectResult HataDon(Sonuc s) => Problem(detail: s.Hata, statusCode: s.Tur switch
    {
        HataTuru.Bulunamadi => 404,
        HataTuru.Yasak => 403,
        HataTuru.Cakisma => 409,
        _ => 400
    });
}
