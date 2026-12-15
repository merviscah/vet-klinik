using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

public class RaporServisi(VetContext db)
{
    /// <summary>Hizmete göre randevu sayısı ve ciro. Ciroya yalnızca tamamlanan randevular girer.</summary>
    public async Task<List<HizmetRaporDto>> HizmetRaporuAsync(DateOnly? ilk, DateOnly? son)
    {
        var altSinir = ilk?.ToDateTime(TimeOnly.MinValue) ?? DateTime.MinValue;
        var ustSinir = son?.ToDateTime(TimeOnly.MaxValue) ?? DateTime.MaxValue;

        var satirlar = await db.Randevular
            .Where(r => r.Baslangic >= altSinir && r.Baslangic <= ustSinir)
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad, r.Hizmet.Tur })
            .Select(g => new
            {
                g.Key,
                Sayi = g.Count(),
                Tamamlanan = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                Ciro = g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)
            })
            .ToListAsync();

        return satirlar
            .Select(s => new HizmetRaporDto(s.Key.HizmetId, s.Key.Ad, s.Key.Tur.Goster(), s.Sayi, s.Tamamlanan, s.Ciro))
            .OrderByDescending(s => s.Ciro).ThenByDescending(s => s.RandevuSayisi).ToList();
    }
}
