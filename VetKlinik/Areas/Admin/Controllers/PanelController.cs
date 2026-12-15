using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Areas.Admin.Controllers;

public record PanelModel(List<Randevu> Bekleyenler, List<Randevu> Bugun, int HekimSayisi, int HayvanSayisi, int UyeSayisi);

public class PanelController(RandevuServisi randevular, HayvanServisi hayvanlar, VeterinerServisi veterinerler,
    KlinikServisi klinik, UserManager<Kullanici> kullanicilar) : AdminTemeli
{
    public async Task<IActionResult> Index()
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        return View(new PanelModel(
            await randevular.ListeleAsync(Kim, RandevuDurumu.Bekliyor),
            await randevular.ListeleAsync(Kim, null, bugun, bugun),
            (await veterinerler.ListeleAsync()).Count,
            (await hayvanlar.ListeleAsync(Kim)).Count,
            (await kullanicilar.GetUsersInRoleAsync(Roller.Uye)).Count));
    }

    /// <summary>Tabloyu sayfadaki JavaScript, /api/raporlar/hizmetler ucundan doldurur.</summary>
    public IActionResult Rapor() => View();

    public async Task<IActionResult> Klinik()
    {
        var k = await klinik.GetirAsync();
        return View(new KlinikForm
        {
            Ad = k.Ad, Adres = k.Adres, Telefon = k.Telefon,
            Gunler = k.CalismaSaatleri.OrderBy(c => ((int)c.Gun + 6) % 7) // pazartesi başa gelsin
                .Select(c => new GunForm { Gun = c.Gun, Acik = c.Acik, Acilis = c.Acilis, Kapanis = c.Kapanis }).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var sonuc = await klinik.GuncelleAsync(f);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("", sonuc.Hata!);
            return View(f);
        }
        Bildir(sonuc, "Klinik bilgileri kaydedildi.");
        return RedirectToAction(nameof(Klinik));
    }
}
