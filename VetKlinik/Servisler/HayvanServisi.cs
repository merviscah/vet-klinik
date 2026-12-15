using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

/// <summary>Evcil hayvanlar ve aşı kayıtları.</summary>
public class HayvanServisi(VetContext db, FotografDeposu fotograflar)
{
    /// <summary>Üye kendi hayvanlarını, hekim randevusu olan hayvanları, Admin hepsini görür.</summary>
    private IQueryable<EvcilHayvan> Gorunur(IstekSahibi kim)
    {
        if (kim.Admin) return db.EvcilHayvanlar;
        if (kim.Veteriner)
            return db.EvcilHayvanlar.Where(h => h.Randevular.Any(r =>
                r.Veteriner.KullaniciId == kim.Id && RandevuKurallari.SaatiDolduranlar.Contains(r.Durum)));
        return db.EvcilHayvanlar.Where(h => h.SahipId == kim.Id);
    }

    public Task<List<EvcilHayvan>> ListeleAsync(IstekSahibi kim) =>
        Gorunur(kim).AsNoTracking().Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync();

    public Task<EvcilHayvan?> GetirAsync(int id, IstekSahibi kim) =>
        Gorunur(kim).AsNoTracking().Include(h => h.Sahip).Include(h => h.Asilar).FirstOrDefaultAsync(h => h.Id == id);

    public static HayvanDto DtoYap(EvcilHayvan h) => new(h.Id, h.Ad, h.Tur.Goster(), h.Irk, h.DogumTarihi, h.Kilo);

    public async Task<Sonuc<int>> EkleAsync(HayvanForm f, IstekSahibi kim)
    {
        if (kim.Veteriner) return new(0, "Hekim hesabıyla hayvan kaydı açılamaz.", HataTuru.Yasak);
        var sahipId = kim.Admin ? f.SahipId : kim.Id;
        if (sahipId is null || !await db.Users.AnyAsync(u => u.Id == sahipId)) return new(0, "Hayvanın sahibini seçin.");

        var hayvan = new EvcilHayvan { SahipId = sahipId };
        var foto = await FotografIsleAsync(hayvan, f.Fotograf);
        if (!foto.Basarili) return Sonuc<int>.Hatali(foto);
        Aktar(f, hayvan);
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return hayvan.Id;
    }

    public async Task<Sonuc> GuncelleAsync(HayvanForm f, IstekSahibi kim)
    {
        if (kim.Veteriner) return new("Hayvan bilgilerini sahibi veya Admin değiştirir.", HataTuru.Yasak);
        var hayvan = await Gorunur(kim).FirstOrDefaultAsync(h => h.Id == f.Id);
        if (hayvan is null) return Sonuc.Bulunamadi;

        var eskiFoto = hayvan.FotografDosyasi;
        var foto = await FotografIsleAsync(hayvan, f.Fotograf);
        if (!foto.Basarili) return foto;
        Aktar(f, hayvan);
        await db.SaveChangesAsync();
        if (eskiFoto != hayvan.FotografDosyasi) fotograflar.Sil(eskiFoto);
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> SilAsync(int id, IstekSahibi kim)
    {
        if (kim.Veteriner) return new("Hayvan kaydını sahibi veya Admin siler.", HataTuru.Yasak);
        var hayvan = await Gorunur(kim).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return Sonuc.Bulunamadi;
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return new("Randevu geçmişi olan hayvan silinemez.", HataTuru.Cakisma);
        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları da birlikte silinir (cascade)
        await db.SaveChangesAsync();
        fotograflar.Sil(hayvan.FotografDosyasi);
        return Sonuc.Tamam;
    }

    private static void Aktar(HayvanForm f, EvcilHayvan h)
    {
        h.Ad = f.Ad.Trim();
        h.Tur = f.Tur!.Value;
        h.Irk = f.Irk.Trim();
        h.DogumTarihi = f.DogumTarihi!.Value;
        h.Kilo = f.Kilo!.Value;
    }

    private async Task<Sonuc> FotografIsleAsync(EvcilHayvan hayvan, IFormFile? dosya)
    {
        if (dosya is null) return Sonuc.Tamam;
        var sonuc = await fotograflar.KaydetAsync(dosya);
        if (sonuc.Basarili) hayvan.FotografDosyasi = sonuc.Deger;
        return sonuc;
    }

    // ---------- Aşılar ----------

    public async Task<Sonuc<AsiTakvimiDto>> AsiTakvimiAsync(int hayvanId, IstekSahibi kim)
    {
        var hayvan = await GetirAsync(hayvanId, kim);
        if (hayvan is null) return new(null, "Evcil hayvan bulunamadı.", HataTuru.Bulunamadi);
        return TakvimYap(hayvan);
    }

    /// <summary>MCP için ada göre arama. Aynı adda birden fazla hayvan olabileceğinden liste döner.</summary>
    public async Task<List<EvcilHayvan>> AdaGoreBulAsync(string ad, IstekSahibi kim)
    {
        // SQLite "İ/ı" harflerini büyük-küçük eşleştiremez; karşılaştırma Türkçe kültürle bellekte yapılır.
        var hepsi = await Gorunur(kim).AsNoTracking().Include(h => h.Asilar).ToListAsync();
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        return hepsi.Where(h => string.Compare(h.Ad, ad.Trim(), turkce, CompareOptions.IgnoreCase) == 0).ToList();
    }

    public static AsiTakvimiDto TakvimYap(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        // Her aşının yalnızca son kaydı sonraki dozu belirler; eski kayıtların doz tarihi zaten karşılanmıştır.
        var sonDozlar = hayvan.Asilar.GroupBy(a => a.AsiAdi)
            .Select(g => g.OrderByDescending(a => a.YapildigiTarih).First())
            .Where(a => a.SonrakiDozTarihi is not null)
            .OrderBy(a => a.SonrakiDozTarihi).Select(AsiDtoYap).ToList();
        return new(hayvan.Id, hayvan.Ad,
            Gecmis: hayvan.Asilar.OrderByDescending(a => a.YapildigiTarih).Select(AsiDtoYap).ToList(),
            Yaklasan: sonDozlar.Where(a => a.SonrakiDozTarihi >= bugun).ToList(),
            Geciken: sonDozlar.Where(a => a.SonrakiDozTarihi < bugun).ToList());
    }

    private static AsiDto AsiDtoYap(AsiKaydi a) => new(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi);

    public Task<AsiKaydi?> AsiGetirAsync(int id, IstekSahibi kim)
    {
        var gorunenler = Gorunur(kim);
        return db.AsiKayitlari.Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id && gorunenler.Any(h => h.Id == a.EvcilHayvanId));
    }

    /// <summary>Id 0 ise yeni kayıt ekler, değilse günceller.</summary>
    public async Task<Sonuc> AsiKaydetAsync(AsiForm f, IstekSahibi kim)
    {
        if (!AsiYazabilir(kim)) return new("Aşı kaydını hekim veya Admin girer.", HataTuru.Yasak);
        AsiKaydi? asi;
        if (f.Id == 0)
        {
            if (!await Gorunur(kim).AnyAsync(h => h.Id == f.EvcilHayvanId)) return Sonuc.Bulunamadi;
            asi = new AsiKaydi { EvcilHayvanId = f.EvcilHayvanId };
            db.AsiKayitlari.Add(asi);
        }
        else
        {
            asi = await AsiGetirAsync(f.Id, kim);
            if (asi is null) return Sonuc.Bulunamadi;
        }
        asi.AsiAdi = f.AsiAdi.Trim();
        asi.YapildigiTarih = f.YapildigiTarih!.Value;
        asi.SonrakiDozTarihi = f.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc<int>> AsiSilAsync(int id, IstekSahibi kim)
    {
        if (!AsiYazabilir(kim)) return new(0, "Aşı kaydını hekim veya Admin siler.", HataTuru.Yasak);
        var asi = await AsiGetirAsync(id, kim);
        if (asi is null) return Sonuc<int>.Hatali(Sonuc.Bulunamadi);
        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        return asi.EvcilHayvanId;
    }

    private static bool AsiYazabilir(IstekSahibi kim) => kim.Admin || kim.Veteriner;
}
