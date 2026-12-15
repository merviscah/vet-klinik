using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

/// <summary>Klinik bilgisi, çalışma saatleri, hizmetler ve uzmanlık alanları.</summary>
public class KlinikServisi(VetContext db)
{
    public Task<Klinik> GetirAsync() => db.Klinikler.Include(k => k.CalismaSaatleri).FirstAsync();

    public async Task<Sonuc> GuncelleAsync(KlinikForm f)
    {
        if (f.Gunler.Any(g => g.Acik && g.Acilis >= g.Kapanis)) return new("Kapanış saati açılıştan sonra olmalı.");
        var klinik = await GetirAsync();
        klinik.Ad = f.Ad.Trim();
        klinik.Adres = f.Adres.Trim();
        klinik.Telefon = f.Telefon.Trim();
        foreach (var saat in klinik.CalismaSaatleri)
        {
            var gun = f.Gunler.FirstOrDefault(g => g.Gun == saat.Gun);
            if (gun is null) continue;
            saat.Acik = gun.Acik;
            saat.Acilis = gun.Acilis!.Value;
            saat.Kapanis = gun.Kapanis!.Value;
        }
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    // ---------- Hizmetler ----------

    public Task<List<Hizmet>> HizmetlerAsync(bool yalnizAktif = true) =>
        db.Hizmetler.AsNoTracking().Where(h => h.Aktif || !yalnizAktif).OrderBy(h => h.Tur).ThenBy(h => h.Ad).ToListAsync();

    public static HizmetDto DtoYap(Hizmet h) => new(h.Id, h.Ad, h.Tur.Goster(), h.Aciklama, h.SureDakika, h.Ucret);

    public Task<Hizmet?> HizmetGetirAsync(int id) => db.Hizmetler.FirstOrDefaultAsync(h => h.Id == id);

    public async Task<Sonuc> HizmetKaydetAsync(HizmetForm f)
    {
        var ad = f.Ad.Trim();
        if (await db.Hizmetler.AnyAsync(h => h.Ad == ad && h.Id != f.Id)) return new("Bu adda bir hizmet var.", HataTuru.Cakisma);
        var hizmet = f.Id == 0 ? new Hizmet() : await HizmetGetirAsync(f.Id);
        if (hizmet is null) return Sonuc.Bulunamadi;
        hizmet.Ad = ad;
        hizmet.Tur = f.Tur!.Value;
        hizmet.Aciklama = f.Aciklama?.Trim();
        hizmet.SureDakika = f.SureDakika!.Value;
        hizmet.Ucret = f.Ucret!.Value;
        hizmet.Aktif = f.Aktif;
        if (f.Id == 0) db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> HizmetSilAsync(int id)
    {
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
            return new("Bu hizmetle alınmış randevular var. Silmek yerine randevuya kapatın.", HataTuru.Cakisma);
        return await db.Hizmetler.Where(h => h.Id == id).ExecuteDeleteAsync() == 0 ? Sonuc.Bulunamadi : Sonuc.Tamam;
    }

    // ---------- Uzmanlıklar ----------

    public Task<List<Uzmanlik>> UzmanliklarAsync() =>
        db.Uzmanliklar.AsNoTracking().Include(u => u.Veterinerler).OrderBy(u => u.Ad).ToListAsync();

    public async Task<Sonuc> UzmanlikKaydetAsync(UzmanlikForm f)
    {
        var ad = f.Ad.Trim();
        if (await db.Uzmanliklar.AnyAsync(u => u.Ad == ad && u.Id != f.Id)) return new("Bu uzmanlık zaten var.", HataTuru.Cakisma);
        var uzmanlik = f.Id == 0 ? new Uzmanlik() : await db.Uzmanliklar.FindAsync(f.Id);
        if (uzmanlik is null) return Sonuc.Bulunamadi;
        uzmanlik.Ad = ad;
        if (f.Id == 0) db.Uzmanliklar.Add(uzmanlik);
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> UzmanlikSilAsync(int id) =>
        await db.Uzmanliklar.Where(u => u.Id == id).ExecuteDeleteAsync() == 0 ? Sonuc.Bulunamadi : Sonuc.Tamam;
}
