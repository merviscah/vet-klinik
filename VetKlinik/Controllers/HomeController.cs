using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

public record AnaSayfaModel(Klinik Klinik, List<Hizmet> Hizmetler, List<Veteriner> Veterinerler);

public class HomeController(KlinikServisi klinik, VeterinerServisi veterinerler) : Controller
{
    public async Task<IActionResult> Index() =>
        View(new AnaSayfaModel(await klinik.GetirAsync(), await klinik.HizmetlerAsync(), await veterinerler.ListeleAsync()));

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Hata(int? kod) => View(kod);
}
