using VetKlinik.Models.Varliklar;

namespace VetKlinik.Servisler;

/// <summary>Veritabanına dokunmayan saf zaman hesapları.</summary>
public static class RandevuKurallari
{
    /// <summary>Boş saatler bu aralıkla önerilir: 09:00, 09:30, 10:00...</summary>
    public const int AdimDakika = 30;

    /// <summary>Bu durumdaki randevular hekimin saatini dolu tutar. Reddedilen ve iptal edilenler tutmaz.</summary>
    public static readonly RandevuDurumu[] SaatiDolduranlar =
        [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi];

    /// <summary>
    /// İki aralık, biri bitmeden diğeri başlıyorsa çakışır.
    /// 10:00-10:30 ile 10:30-11:00 çakışmaz, çünkü karşılaştırma kesin küçüktür.
    /// </summary>
    public static bool Cakisir(DateTime bas1, DateTime bit1, DateTime bas2, DateTime bit2) =>
        bas1 < bit2 && bas2 < bit1;

    /// <summary>Randevunun tamamı (süresi dahil) verilen saat aralığının içinde mi?</summary>
    public static bool IcindeMi(DateTime baslangic, DateTime bitis, TimeOnly acilis, TimeOnly kapanis) =>
        baslangic >= baslangic.Date + acilis.ToTimeSpan() && bitis <= baslangic.Date + kapanis.ToTimeSpan();
}
