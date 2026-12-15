using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

[Authorize]
public class HayvanlarController(HayvanServisi hayvanlar, FotografDeposu fotograflar, UserManager<Kullanici> kullanicilar) : TemelController
{
    private const string Yazanlar = Roller.Uye + "," + Roller.Admin;

    public async Task<IActionResult> Index() => View(await hayvanlar.ListeleAsync(Kim));

    public async Task<IActionResult> Detay(int id)
    {
        var h = await hayvanlar.GetirAsync(id, Kim);
        return h is null ? NotFound() : View(h);
    }

    public async Task<IActionResult> Fotograf(int id)
    {
        var dosya = fotograflar.Bul((await hayvanlar.GetirAsync(id, Kim))?.FotografDosyasi);
        return dosya is null ? NotFound() : PhysicalFile(dosya.Value.Yol, dosya.Value.Tip);
    }

    [Authorize(Roles = Yazanlar)]
    public Task<IActionResult> Yeni() => FormGoster(new HayvanForm());

    [Authorize(Roles = Yazanlar)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var h = await hayvanlar.GetirAsync(id, Kim);
        if (h is null) return NotFound();
        return await FormGoster(new HayvanForm { Id = h.Id, Ad = h.Ad, Tur = h.Tur, Irk = h.Irk, DogumTarihi = h.DogumTarihi, Kilo = h.Kilo });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Yazanlar)]
    public async Task<IActionResult> Kaydet(HayvanForm f)
    {
        if (!ModelState.IsValid) return await FormGoster(f);
        Sonuc sonuc;
        if (f.Id == 0)
        {
            var eklenen = await hayvanlar.EkleAsync(f, Kim);
            f.Id = eklenen.Deger;
            sonuc = eklenen;
        }
        else sonuc = await hayvanlar.GuncelleAsync(f, Kim);

        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return await FormGoster(f);
        }
        Bildir(sonuc, $"{f.Ad} kaydedildi.");
        return RedirectToAction(nameof(Detay), new { id = f.Id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Yazanlar)]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await hayvanlar.SilAsync(id, Kim);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        Bildir(sonuc, "Hayvan kaydı silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormGoster(HayvanForm f)
    {
        if (Kim.Admin && f.Id == 0) ViewBag.Sahipler = await kullanicilar.GetUsersInRoleAsync(Roller.Uye);
        return View("Form", f);
    }
}
