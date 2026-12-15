using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

/// <summary>Aşı kaydını hekim ve Admin girer; üye kayıtları hayvanın sayfasında görür.</summary>
[Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
public class AsilarController(HayvanServisi hayvanlar) : TemelController
{
    public Task<IActionResult> Yeni(int hayvanId) =>
        FormGoster(new AsiForm { EvcilHayvanId = hayvanId, YapildigiTarih = DateOnly.FromDateTime(DateTime.Today) });

    public async Task<IActionResult> Duzenle(int id)
    {
        var a = await hayvanlar.AsiGetirAsync(id, Kim);
        if (a is null) return NotFound();
        return await FormGoster(new AsiForm { Id = a.Id, EvcilHayvanId = a.EvcilHayvanId, AsiAdi = a.AsiAdi, YapildigiTarih = a.YapildigiTarih, SonrakiDozTarihi = a.SonrakiDozTarihi });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(AsiForm f)
    {
        if (!ModelState.IsValid) return await FormGoster(f);
        var sonuc = await hayvanlar.AsiKaydetAsync(f, Kim);
        if (!sonuc.Basarili) return NotFound();
        Bildir(sonuc, "Aşı kaydı kaydedildi.");
        return RedirectToAction("Detay", "Hayvanlar", new { id = f.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await hayvanlar.AsiSilAsync(id, Kim);
        if (!sonuc.Basarili) return NotFound();
        Bildir(sonuc, "Aşı kaydı silindi.");
        return RedirectToAction("Detay", "Hayvanlar", new { id = sonuc.Deger });
    }

    private async Task<IActionResult> FormGoster(AsiForm f)
    {
        var hayvan = await hayvanlar.GetirAsync(f.EvcilHayvanId, Kim);
        if (hayvan is null) return NotFound();
        ViewBag.HayvanAdi = hayvan.Ad;
        return View("Form", f);
    }
}
