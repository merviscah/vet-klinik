using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace VetKlinik.Models.Varliklar;

public enum HizmetTuru
{
    [Display(Name = "Muayene")] Muayene,
    [Display(Name = "Aşı")] Asi,
    [Display(Name = "Kısırlaştırma")] Kisirlastirma,
    [Display(Name = "Diş temizliği")] DisTemizligi,
    [Display(Name = "Tıraş ve bakım")] TirasBakim,
    [Display(Name = "Diğer")] Diger
}

public enum HayvanTuru
{
    [Display(Name = "Kedi")] Kedi,
    [Display(Name = "Köpek")] Kopek,
    [Display(Name = "Kuş")] Kus,
    [Display(Name = "Tavşan")] Tavsan,
    [Display(Name = "Sürüngen")] Surungen,
    [Display(Name = "Diğer")] Diger
}

public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "İptal edildi")] IptalEdildi,
    [Display(Name = "Tamamlandı")] Tamamlandi
}

public static class EnumUzantilari
{
    /// <summary>Enum değerinin [Display] ile verilen Türkçe adını döndürür.</summary>
    public static string Goster(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();
}
