using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Formlar;
using VetKlinik.Servisler;

namespace VetKlinik.Areas.Admin.Controllers;

public class VeterinerlerController(VeterinerServisi veterinerler, KlinikServisi klinik) : AdminTemeli
{
    public async Task<IActionResult> Index() => View(await veterinerler.ListeleAsync(yalnizAktif: false));

    public Task<IActionResult> Yeni() => FormGoster(new VeterinerForm());

    public async Task<IActionResult> Duzenle(int id)
    {
        var v = await veterinerler.GetirAsync(id);
        return v is null ? NotFound() : await FormGoster(new VeterinerForm
        {
            Id = v.Id, AdSoyad = v.AdSoyad, Eposta = v.Kullanici.Email!, Aktif = v.Aktif,
            UzmanlikIdleri = v.Uzmanliklar.Select(u => u.Id).ToList(), HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(VeterinerForm f)
    {
        if (!ModelState.IsValid) return await FormGoster(f);
        var sonuc = await veterinerler.KaydetAsync(f);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return await FormGoster(f);
        }
        if (f.Id != 0)
        {
            Bildir(sonuc, $"{f.AdSoyad} kaydedildi.");
            return RedirectToAction(nameof(Index));
        }
        Bildir(sonuc, $"{f.AdSoyad} eklendi. Randevu alabilmesi için müsaitlik saatlerini girin.");
        return RedirectToAction("Index", "Musaitlik", new { area = "", id = sonuc.Deger });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await veterinerler.SilAsync(id), "Hekim ve giriş hesabı silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormGoster(VeterinerForm f)
    {
        ViewBag.Uzmanliklar = await klinik.UzmanliklarAsync();
        ViewBag.Hizmetler = await klinik.HizmetlerAsync(yalnizAktif: false);
        return View("Form", f);
    }
}
