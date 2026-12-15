using Microsoft.EntityFrameworkCore;
using VetKlinik.Guvenlik;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

public class RandevuServisi(VetContext db)
{
    /// <summary>
    /// Kişinin görebileceği randevular. Bütün okuma ve yazma işlemleri buradan başlar;
    /// adres çubuğunda id değiştiren biri başkasının kaydına ulaşamaz, 404 alır.
    /// </summary>
    private IQueryable<Randevu> Gorunur(IstekSahibi kim)
    {
        if (kim.Admin) return db.Randevular;
        if (kim.Veteriner) return db.Randevular.Where(r => r.Veteriner.KullaniciId == kim.Id);
        return db.Randevular.Where(r => r.EvcilHayvan.SahipId == kim.Id);
    }

    public Task<List<Randevu>> ListeleAsync(IstekSahibi kim, RandevuDurumu? durum = null, DateOnly? ilk = null, DateOnly? son = null)
    {
        var sorgu = Gorunur(kim).AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .AsQueryable();
        if (durum is not null) sorgu = sorgu.Where(r => r.Durum == durum);
        if (ilk is not null)
        {
            var altSinir = ilk.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= altSinir);
        }
        if (son is not null)
        {
            var ustSinir = son.Value.ToDateTime(TimeOnly.MaxValue);
            sorgu = sorgu.Where(r => r.Baslangic <= ustSinir);
        }
        return sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
    }

    public Task<Randevu?> GetirAsync(int id, IstekSahibi kim) =>
        Gorunur(kim).AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);

    public static RandevuDto DtoYap(Randevu r) => new(r.Id, r.EvcilHayvan.Ad, r.Hizmet.Ad, r.Veteriner.AdSoyad,
        r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum.Goster(), r.RedNedeni, r.MuayeneNotu);

    // ---------- Boş saatler ----------

    /// <param name="haricRandevuId">Randevu taşınırken kendi eski saati dolu sayılmasın diye verilir.</param>
    public async Task<Sonuc<List<UygunHekimDto>>> UygunHekimlerAsync(int hizmetId, DateOnly tarih, int? haricRandevuId = null)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null) return new(null, "Hizmet bulunamadı.", HataTuru.Bulunamadi);
        if (tarih < DateOnly.FromDateTime(DateTime.Today)) return new(null, "Geçmiş bir tarih için randevu alınamaz.");

        var calisma = await db.CalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(c => c.Gun == tarih.DayOfWeek && c.Acik);
        if (calisma is null) return new List<UygunHekimDto>(); // klinik o gün kapalı

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        var hekimler = await db.Veterinerler.AsNoTracking().AsSplitQuery()
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId) && v.Musaitlikler.Any(m => m.Gun == tarih.DayOfWeek))
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek))
            .Include(v => v.Randevular.Where(r => r.Baslangic < gunSonu && r.Bitis > gunBasi
                && r.Id != haricRandevuId && RandevuKurallari.SaatiDolduranlar.Contains(r.Durum)))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var sonuc = new List<UygunHekimDto>();
        foreach (var v in hekimler)
        {
            var saatler = new List<string>();
            foreach (var m in v.Musaitlikler.OrderBy(m => m.Baslangic))
            {
                var sinir = tarih.ToDateTime(m.Bitis);
                for (var bas = tarih.ToDateTime(m.Baslangic); bas.AddMinutes(hizmet.SureDakika) <= sinir; bas = bas.AddMinutes(RandevuKurallari.AdimDakika))
                {
                    var bit = bas.AddMinutes(hizmet.SureDakika);
                    if (bas > DateTime.Now
                        && RandevuKurallari.IcindeMi(bas, bit, calisma.Acilis, calisma.Kapanis)
                        && !v.Randevular.Any(r => RandevuKurallari.Cakisir(bas, bit, r.Baslangic, r.Bitis)))
                        saatler.Add(bas.ToString("HH:mm"));
                }
            }
            if (saatler.Count > 0)
                sonuc.Add(new(v.Id, v.AdSoyad, v.Uzmanliklar.Select(u => u.Ad).ToList(), saatler));
        }
        return sonuc;
    }

    // ---------- Oluşturma ve değiştirme ----------

    public async Task<Sonuc<Randevu>> OlusturAsync(IstekSahibi kim, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic, string? not)
    {
        if (kim.Veteriner) return new(null, "Hekim hesabıyla randevu alınamaz.", HataTuru.Yasak);

        // Transaction, "saat boş mu?" kontrolü ile kaydı tek işlem yapar. SQLite'ta yazma kilidi
        // baştan alındığı için aynı anda gelen iki istek aynı saati kapamaz.
        await using var islem = await db.Database.BeginTransactionAsync();

        var kontrol = await KontrolEtAsync(kim, hayvanId, hizmetId, veterinerId, baslangic, null);
        if (!kontrol.Basarili) return Sonuc<Randevu>.Hatali(kontrol);
        var hizmet = kontrol.Deger!;

        var randevu = new Randevu { EvcilHayvanId = hayvanId, SahipNotu = Temizle(not), OlusturulmaTarihi = DateTime.Now };
        Yerlestir(randevu, hizmet, veterinerId, baslangic);
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return (await GetirAsync(randevu.Id, kim))!;
    }

    public async Task<Sonuc> GuncelleAsync(IstekSahibi kim, int id, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic, string? not)
    {
        if (kim.Veteriner) return new("Randevuyu yalnızca hayvan sahibi veya Admin değiştirebilir.", HataTuru.Yasak);

        await using var islem = await db.Database.BeginTransactionAsync();
        var randevu = await Gorunur(kim).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return Sonuc.Bulunamadi;
        if (!DegistirilebilirMi(randevu)) return new("Bu randevu artık değiştirilemez.");

        var kontrol = await KontrolEtAsync(kim, hayvanId, hizmetId, veterinerId, baslangic, id);
        if (!kontrol.Basarili) return kontrol;

        randevu.EvcilHayvanId = hayvanId;
        randevu.SahipNotu = Temizle(not);
        Yerlestir(randevu, kontrol.Deger!, veterinerId, baslangic);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return Sonuc.Tamam;
    }

    private static void Yerlestir(Randevu r, Hizmet hizmet, int veterinerId, DateTime baslangic)
    {
        r.HizmetId = hizmet.Id;
        r.VeterinerId = veterinerId;
        r.Baslangic = baslangic;
        r.SureDakika = hizmet.SureDakika;
        r.Bitis = baslangic.AddMinutes(hizmet.SureDakika);
        r.Ucret = hizmet.Ucret;
        r.Durum = RandevuDurumu.Bekliyor; // saati değişen randevu yeniden onaya düşer
    }

    /// <summary>Randevu alınabilmesi için gereken bütün kurallar. Uygun değilse nedenini açıklar.</summary>
    private async Task<Sonuc<Hizmet>> KontrolEtAsync(IstekSahibi kim, int hayvanId, int hizmetId, int veterinerId, DateTime bas, int? haricId)
    {
        static Sonuc<Hizmet> Hata(string mesaj, HataTuru tur = HataTuru.Gecersiz) => new(null, mesaj, tur);

        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && (kim.Admin || h.SahipId == kim.Id)))
            return Hata("Evcil hayvan bulunamadı.", HataTuru.Bulunamadi);

        var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif);
        if (hizmet is null) return Hata("Hizmet bulunamadı.", HataTuru.Bulunamadi);

        var hekim = await db.Veterinerler.AsNoTracking().Include(v => v.Hizmetler).Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId && v.Aktif);
        if (hekim is null) return Hata("Veteriner hekim bulunamadı.", HataTuru.Bulunamadi);
        if (hekim.Hizmetler.All(h => h.Id != hizmetId)) return Hata($"{hekim.AdSoyad}, \"{hizmet.Ad}\" hizmetini vermiyor.");

        if (bas <= DateTime.Now) return Hata("Geçmiş bir saate randevu alınamaz.");
        var bit = bas.AddMinutes(hizmet.SureDakika);

        var calisma = await db.CalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(c => c.Gun == bas.DayOfWeek && c.Acik);
        if (calisma is null) return Hata("Klinik o gün kapalı.");
        if (!RandevuKurallari.IcindeMi(bas, bit, calisma.Acilis, calisma.Kapanis))
            return Hata($"Randevu {bas:HH:mm}-{bit:HH:mm} sürüyor; klinik o gün {calisma.Acilis:HH:mm}-{calisma.Kapanis:HH:mm} arasında açık.");

        if (!hekim.Musaitlikler.Any(m => m.Gun == bas.DayOfWeek && RandevuKurallari.IcindeMi(bas, bit, m.Baslangic, m.Bitis)))
            return Hata($"{hekim.AdSoyad}, {bas:HH:mm}-{bit:HH:mm} aralığında müsait değil.");

        var dolu = db.Randevular.Where(r => r.Id != haricId
            && RandevuKurallari.SaatiDolduranlar.Contains(r.Durum)
            && r.Baslangic < bit && bas < r.Bitis); // RandevuKurallari.Cakisir'in SQL'e çevrilebilen hâli

        // Diğer randevunun kime ait olduğu söylenmez, yalnızca saat aralığı verilir.
        var cakisan = await dolu.Where(r => r.VeterinerId == veterinerId).OrderBy(r => r.Baslangic).FirstOrDefaultAsync();
        if (cakisan is not null)
            return Hata($"{hekim.AdSoyad} için {cakisan.Baslangic:HH:mm}-{cakisan.Bitis:HH:mm} arası dolu. Bu hizmet {hizmet.SureDakika} dakika sürdüğünden {bas:HH:mm} uygun değil.", HataTuru.Cakisma);

        if (await dolu.AnyAsync(r => r.EvcilHayvanId == hayvanId))
            return Hata("Bu hayvanın aynı saatte başka bir randevusu var.", HataTuru.Cakisma);

        return hizmet;
    }

    // ---------- Durum değişiklikleri ----------

    /// <summary>Bekleyen veya onaylı, henüz başlamamış randevu değiştirilebilir ve iptal edilebilir.</summary>
    public static bool DegistirilebilirMi(Randevu r) =>
        r.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi && r.Baslangic > DateTime.Now;

    public async Task<Sonuc> OnaylaAsync(int id, IstekSahibi kim)
    {
        var (randevu, hata) = await KararIcinGetirAsync(id, kim);
        if (randevu is null) return hata!;
        if (randevu.Baslangic <= DateTime.Now) return new("Saati geçmiş randevu onaylanamaz.");
        randevu.Durum = RandevuDurumu.Onaylandi;
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> ReddetAsync(int id, IstekSahibi kim, string? neden)
    {
        if (string.IsNullOrWhiteSpace(neden) || neden.Length > 300) return new("Red nedeni gerekli (en fazla 300 karakter).");
        var (randevu, hata) = await KararIcinGetirAsync(id, kim);
        if (randevu is null) return hata!;
        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = neden.Trim();
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    private async Task<(Randevu?, Sonuc?)> KararIcinGetirAsync(int id, IstekSahibi kim)
    {
        if (!kim.Admin && !kim.Veteriner) return (null, new("Randevuyu yalnızca ilgili hekim veya Admin onaylar.", HataTuru.Yasak));
        var randevu = await Gorunur(kim).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return (null, Sonuc.Bulunamadi);
        if (randevu.Durum != RandevuDurumu.Bekliyor) return (null, new("Yalnızca bekleyen randevular onaylanır veya reddedilir."));
        return (randevu, null);
    }

    /// <summary>Muayene notunu kaydeder ve randevuyu tamamlar. Tamamlanmış randevuda notu günceller.</summary>
    public async Task<Sonuc> MuayeneNotuYazAsync(int id, IstekSahibi kim, string? not)
    {
        if (!kim.Veteriner) return new("Muayene notunu yalnızca ilgili hekim yazar.", HataTuru.Yasak);
        if (string.IsNullOrWhiteSpace(not) || not.Length > 2000) return new("Muayene notu gerekli (en fazla 2000 karakter).");
        var randevu = await Gorunur(kim).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return Sonuc.Bulunamadi;
        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi)) return new("Önce randevu onaylanmalı.");
        if (randevu.Baslangic > DateTime.Now) return new("Randevu saati gelmeden muayene notu yazılamaz.");
        randevu.MuayeneNotu = not.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> IptalEtAsync(int id, IstekSahibi kim)
    {
        if (kim.Veteriner) return new("Hekim iptal edemez; bekleyen randevuyu reddedebilir.", HataTuru.Yasak);
        var randevu = await Gorunur(kim).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null) return Sonuc.Bulunamadi;
        if (!DegistirilebilirMi(randevu)) return new("Bu randevu artık iptal edilemez.");
        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    public async Task<Sonuc> SilAsync(int id, IstekSahibi kim)
    {
        if (!kim.Admin) return new("Kalıcı silme yalnızca Admin içindir.", HataTuru.Yasak);
        var silinen = await db.Randevular.Where(r => r.Id == id).ExecuteDeleteAsync();
        return silinen == 0 ? Sonuc.Bulunamadi : Sonuc.Tamam;
    }

    private static string? Temizle(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}
