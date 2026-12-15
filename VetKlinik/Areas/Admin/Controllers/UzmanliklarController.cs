using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Formlar;
using VetKlinik.Servisler;

namespace VetKlinik.Areas.Admin.Controllers;

public class UzmanliklarController(KlinikServisi klinik) : AdminTemeli
{
    public async Task<IActionResult> Index() => View(await klinik.UzmanliklarAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kaydet(UzmanlikForm f)
    {
        var sonuc = ModelState.IsValid
            ? await klinik.UzmanlikKaydetAsync(f)
            : new Sonuc(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
        Bildir(sonuc, "Uzmanlık kaydedildi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        Bildir(await klinik.UzmanlikSilAsync(id), "Uzmanlık silindi.");
        return RedirectToAction(nameof(Index));
    }
}
