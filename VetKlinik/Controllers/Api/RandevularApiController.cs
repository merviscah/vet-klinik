using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[Route("api/randevular"), Authorize(AuthenticationSchemes = Semalar)]
public class RandevularApiController(RandevuServisi randevular) : ApiTemeli
{
    /// GET /api/randevular?durum=Bekliyor&ilk=2027-01-01&son=2027-01-31
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateOnly? ilk, DateOnly? son) =>
        (await randevular.ListeleAsync(Kim, durum, ilk, son)).Select(RandevuServisi.DtoYap).ToList();

    /// GET /api/randevular/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await randevular.GetirAsync(id, Kim);
        return r is null ? HataDon(Sonuc.Bulunamadi) : RandevuServisi.DtoYap(r);
    }

    /// POST /api/randevular  (201 + Location; saat doluysa 409)
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuIstekDto istek)
    {
        // Saatler klinik saatidir. İstemci "Z" veya ofset gönderirse yerel saate çevrilir.
        var baslangic = istek.Baslangic!.Value;
        if (baslangic.Kind == DateTimeKind.Utc) baslangic = baslangic.ToLocalTime();
        baslangic = DateTime.SpecifyKind(baslangic, DateTimeKind.Unspecified);

        var sonuc = await randevular.OlusturAsync(Kim, istek.HayvanId!.Value, istek.HizmetId!.Value, istek.VeterinerId!.Value, baslangic, istek.Not);
        if (!sonuc.Basarili) return HataDon(sonuc);
        var dto = RandevuServisi.DtoYap(sonuc.Deger!);
        return CreatedAtAction(nameof(Getir), new { id = dto.Id }, dto);
    }
}
