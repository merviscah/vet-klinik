using Microsoft.AspNetCore.Mvc;
using VetKlinik.Guvenlik;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers;

/// <summary>MVC controller'larının ortak yardımcıları.</summary>
public abstract class TemelController : Controller
{
    protected IstekSahibi Kim => IstekSahibi.Olustur(User);

    /// <summary>İşlem sonucunu bir sonraki sayfada üstte gösterilecek mesaja çevirir.</summary>
    protected void Bildir(Sonuc sonuc, string basariMesaji)
    {
        if (sonuc.Basarili) TempData["Mesaj"] = basariMesaji;
        else TempData["Hata"] = sonuc.Hata;
    }
}
