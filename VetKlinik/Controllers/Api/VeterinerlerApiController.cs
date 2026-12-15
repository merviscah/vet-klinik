using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Dto;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
public class VeterinerlerApiController(VeterinerServisi veterinerler, RandevuServisi randevular) : ApiTemeli
{
    /// GET /api/veterinerler?uzmanlik=Cerrahi&hizmetId=1
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId) =>
        (await veterinerler.ListeleAsync(true, uzmanlik, hizmetId)).Select(VeterinerServisi.DtoYap).ToList();

    /// GET /api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var v = await veterinerler.GetirAsync(id);
        return v is { Aktif: true } ? VeterinerServisi.DtoYap(v) : HataDon(Sonuc.Bulunamadi);
    }

    /// GET /api/veterinerler/uygun?hizmetId=1&tarih=2027-01-04
    /// Randevu sayfasındaki saat listesi de bu ucu kullanır (wwwroot/js/randevu.js).
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun(
        [Required(ErrorMessage = "hizmetId gerekli.")] int? hizmetId,
        [Required(ErrorMessage = "tarih gerekli (YYYY-AA-GG).")] DateOnly? tarih,
        int? haricRandevuId)
    {
        var sonuc = await randevular.UygunHekimlerAsync(hizmetId!.Value, tarih!.Value, haricRandevuId);
        return sonuc.Basarili ? sonuc.Deger! : HataDon(sonuc);
    }
}
