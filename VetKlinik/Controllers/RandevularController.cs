using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController(RandevuServisi randevular, HayvanServisi hayvanlar, KlinikServisi klinik) : TemelController
{
    private const string Alanlar = Roller.Uye + "," + Roller.Admin;
    private const string KararVerenler = Roller.Veteriner + "," + Roller.Admin;

    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        ViewBag.Durum = durum;
        return View(await randevular.ListeleAsync(Kim, durum));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var r = await randevular.GetirAsync(id, Kim);
        return r is null ? NotFound() : View(r);
    }

    [Authorize(Roles = Alanlar)]
    public Task<IActionResult> Yeni(int? hayvanId, int? hizmetId) =>
        FormGoster(new RandevuForm { EvcilHayvanId = hayvanId, HizmetId = hizmetId });

    [Authorize(Roles = Alanlar)]
    public async Task<IActionResult> Duzenle(int id)
    {
        var r = await randevular.GetirAsync(id, Kim);
        if (r is null) return NotFound();
        if (!RandevuServisi.DegistirilebilirMi(r))
        {
            TempData["Hata"] = "Bu randevu artık değiştirilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        return await FormGoster(new RandevuForm
        {
            Id = r.Id, EvcilHayvanId = r.EvcilHayvanId, HizmetId = r.HizmetId, VeterinerId = r.VeterinerId, SahipNotu = r.SahipNotu,
            Tarih = DateOnly.FromDateTime(r.Baslangic), Saat = TimeOnly.FromDateTime(r.Baslangic)
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Alanlar)]
    public async Task<IActionResult> Kaydet(RandevuForm f)
    {
        if (!ModelState.IsValid) return await FormGoster(f);
        var baslangic = f.Tarih!.Value.ToDateTime(f.Saat!.Value);
        Sonuc sonuc;
        if (f.Id == 0)
        {
            var yeni = await randevular.OlusturAsync(Kim, f.EvcilHayvanId!.Value, f.HizmetId!.Value, f.VeterinerId!.Value, baslangic, f.SahipNotu);
            if (yeni.Basarili) f.Id = yeni.Deger!.Id;
            sonuc = yeni;
        }
        else
            sonuc = await randevular.GuncelleAsync(Kim, f.Id, f.EvcilHayvanId!.Value, f.HizmetId!.Value, f.VeterinerId!.Value, baslangic, f.SahipNotu);

        if (!sonuc.Basarili)
        {
            // Saat uygun değilse kullanıcı nedenini formun üstünde görür ve başka saat seçer.
            ModelState.AddModelError("", sonuc.Hata!);
            return await FormGoster(f);
        }
        Bildir(sonuc, "Randevu isteğiniz alındı. Klinik onayladığında durumu değişecek.");
        return RedirectToAction(nameof(Detay), new { id = f.Id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = KararVerenler)]
    public async Task<IActionResult> Onayla(int id) => Don(await randevular.OnaylaAsync(id, Kim), id, "Randevu onaylandı.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = KararVerenler)]
    public async Task<IActionResult> Reddet(int id, string? neden) => Don(await randevular.ReddetAsync(id, Kim, neden), id, "Randevu reddedildi.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, string? not) => Don(await randevular.MuayeneNotuYazAsync(id, Kim, not), id, "Muayene notu kaydedildi.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Alanlar)]
    public async Task<IActionResult> IptalEt(int id) => Don(await randevular.IptalEtAsync(id, Kim), id, "Randevu iptal edildi.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await randevular.SilAsync(id, Kim), "Randevu silindi.");
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Don(Sonuc sonuc, int id, string mesaj)
    {
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        Bildir(sonuc, mesaj);
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> FormGoster(RandevuForm f)
    {
        ViewBag.Hayvanlar = await hayvanlar.ListeleAsync(Kim);
        ViewBag.Hizmetler = await klinik.HizmetlerAsync();
        return View("Form", f);
    }
}
