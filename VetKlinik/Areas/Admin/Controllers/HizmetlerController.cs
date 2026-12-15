using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Formlar;
using VetKlinik.Servisler;

namespace VetKlinik.Areas.Admin.Controllers;

public class HizmetlerController(KlinikServisi klinik) : AdminTemeli
{
    public async Task<IActionResult> Index() => View(await klinik.HizmetlerAsync(yalnizAktif: false));

    public IActionResult Yeni() => View("Form", new HizmetForm());

    public async Task<IActionResult> Duzenle(int id)
    {
        var h = await klinik.HizmetGetirAsync(id);
        return h is null ? NotFound() : View("Form", new HizmetForm
        {
            Id = h.Id, Ad = h.Ad, Tur = h.Tur, Aciklama = h.Aciklama, SureDakika = h.SureDakika, Ucret = h.Ucret, Aktif = h.Aktif
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(HizmetForm f)
    {
        if (!ModelState.IsValid) return View("Form", f);
        var sonuc = await klinik.HizmetKaydetAsync(f);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(nameof(f.Ad), sonuc.Hata!);
            return View("Form", f);
        }
        Bildir(sonuc, $"{f.Ad} kaydedildi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await klinik.HizmetSilAsync(id), "Hizmet silindi.");
        return RedirectToAction(nameof(Index));
    }
}
