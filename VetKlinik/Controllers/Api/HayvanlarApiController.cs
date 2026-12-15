using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dto;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[Route("api/hayvanlar"), Authorize(AuthenticationSchemes = Semalar)]
public class HayvanlarApiController(HayvanServisi hayvanlar) : ApiTemeli
{
    /// GET /api/hayvanlar
    [HttpGet]
    public async Task<ActionResult<List<HayvanDto>>> Listele() =>
        (await hayvanlar.ListeleAsync(Kim)).Select(HayvanServisi.DtoYap).ToList();

    /// GET /api/hayvanlar/1/asilar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await hayvanlar.AsiTakvimiAsync(id, Kim);
        return sonuc.Basarili ? sonuc.Deger! : HataDon(sonuc);
    }
}
