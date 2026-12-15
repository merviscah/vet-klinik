using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Formlar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
public class MusaitlikController(VeterinerServisi veterinerler) : TemelController
{
    /// <param name="id">Hekim id'si. Hekim kendi sayfasını id vermeden açar.</param>
    public async Task<IActionResult> Index(int? id)
    {
        var vet = await veterinerler.MusaitlikIcinGetirAsync(id, Kim);
        return vet is null ? NotFound() : View(vet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(MusaitlikForm f)
    {
        var sonuc = ModelState.IsValid
            ? await veterinerler.MusaitlikEkleAsync(f, Kim)
            : new Sonuc(ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
        if (sonuc.Tur == HataTuru.Bulunamadi) return NotFound();
        Bildir(sonuc, "Müsaitlik eklendi.");
        return RedirectToAction(nameof(Index), new { id = f.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await veterinerler.MusaitlikSilAsync(id, Kim);
        if (!sonuc.Basarili) return NotFound();
        Bildir(sonuc, "Müsaitlik silindi. Alınmış randevular değişmedi.");
        return RedirectToAction(nameof(Index), new { id = sonuc.Deger });
    }
}
