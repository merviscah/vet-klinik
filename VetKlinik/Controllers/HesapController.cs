using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

public class HesapController(UserManager<Kullanici> kullanicilar, SignInManager<Kullanici> oturum, AnahtarServisi anahtarlar) : TemelController
{
    public IActionResult Kayit() => View(new KayitForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var eposta = f.Eposta.Trim();
        var kullanici = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = f.AdSoyad.Trim(), PhoneNumber = f.Telefon };
        var sonuc = await kullanicilar.CreateAsync(kullanici, f.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var mesaj in sonuc.Errors.Select(e => e.Description).Distinct()) ModelState.AddModelError("", mesaj);
            return View(f);
        }
        await kullanicilar.AddToRoleAsync(kullanici, Roller.Uye); // rol formdan alınmaz
        await oturum.SignInAsync(kullanici, isPersistent: false);
        TempData["Mesaj"] = "Hesabınız açıldı. Randevu almak için önce evcil hayvanınızı ekleyin.";
        return RedirectToAction("Yeni", "Hayvanlar");
    }

    public IActionResult Giris(string? returnUrl) => View(new GirisForm { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisForm f)
    {
        if (!ModelState.IsValid) return View(f);
        var sonuc = await oturum.PasswordSignInAsync(f.Eposta.Trim(), f.Sifre, f.BeniHatirla, lockoutOnFailure: true);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError("", sonuc.IsLockedOut
                ? "Çok fazla hatalı deneme yapıldı. Beş dakika sonra tekrar deneyin."
                : "E-posta veya şifre hatalı.");
            return View(f);
        }
        // Yalnızca site içi adrese dönülür (open redirect önlemi).
        if (Url.IsLocalUrl(f.ReturnUrl)) return LocalRedirect(f.ReturnUrl!);
        var kullanici = await kullanicilar.FindByNameAsync(f.Eposta.Trim());
        return await kullanicilar.IsInRoleAsync(kullanici!, Roller.Admin)
            ? RedirectToAction("Index", "Panel", new { area = "Admin" })
            : RedirectToAction("Index", "Randevular");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await oturum.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Yetkisiz()
    {
        Response.StatusCode = 403;
        return View();
    }

    // ---------- Yapay zekâ erişimi ----------

    [Authorize]
    public async Task<IActionResult> Anahtarlar() => View(await anahtarlar.ListeleAsync(Kim.Id));

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur([Required, StringLength(60)] string ad)
    {
        // Yönlendirme yapılmaz: anahtar bir kez, bu cevapta gösterilir ve hiçbir yere yazılmaz.
        if (ModelState.IsValid) ViewBag.YeniAnahtar = await anahtarlar.OlusturAsync(Kim.Id, ad.Trim());
        else ModelState.AddModelError("", "Anahtara en fazla 60 karakterlik bir ad verin.");
        return View("Anahtarlar", await anahtarlar.ListeleAsync(Kim.Id));
    }

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarSil(int id)
    {
        await anahtarlar.SilAsync(id, Kim.Id);
        TempData["Mesaj"] = "Anahtar silindi. Onu kullanan asistan artık bağlanamaz.";
        return RedirectToAction(nameof(Anahtarlar));
    }
}
