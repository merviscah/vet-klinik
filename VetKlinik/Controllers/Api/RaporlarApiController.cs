using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Dto;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[Route("api/raporlar"), Authorize(AuthenticationSchemes = Semalar, Roles = Roller.Admin)]
public class RaporlarApiController(RaporServisi raporlar) : ApiTemeli
{
    /// GET /api/raporlar/hizmetler?ilk=2026-12-01&son=2026-12-31
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> Hizmetler(DateOnly? ilk, DateOnly? son)
    {
        if (ilk > son) return HataDon(new Sonuc("Başlangıç tarihi bitişten sonra olamaz."));
        return await raporlar.HizmetRaporuAsync(ilk, son);
    }
}
