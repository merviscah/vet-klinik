using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Dto;
using VetKlinik.Models.Formlar;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

public class VeterinerServisi(VetContext db, UserManager<Kullanici> kullanicilar)
{
    private IQueryable<Veteriner> Ayrintili => db.Veterinerler.AsSplitQuery()
        .Include(v => v.Kullanici).Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).Include(v => v.Musaitlikler);

    /// <summary>API'deki LINQ filtrelemesi: uzmanlığa ve/veya verdiği hizmete göre.</summary>
    public Task<List<Veteriner>> ListeleAsync(bool yalnizAktif = true, string? uzmanlik = null, int? hizmetId = null)
    {
        var sorgu = Ayrintili.AsNoTracking().Where(v => v.Aktif || !yalnizAktif);
        if (!string.IsNullOrWhiteSpace(uzmanlik)) sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Ad == uzmanlik));
        if (hizmetId is not null) sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        return sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id) => Ayrintili.FirstOrDefaultAsync(v => v.Id == id);

    public static VeterinerDto DtoYap(Veteriner v) => new(v.Id, v.AdSoyad,
        v.Uzmanliklar.Select(u => u.Ad).Order().ToList(), v.Hizmetler.Where(h => h.Aktif).Select(h => h.Ad).Order().ToList());

    /// <summary>Hekimle birlikte giriş hesabını da oluşturur veya günceller.</summary>
    public async Task<Sonuc<int>> KaydetAsync(VeterinerForm f)
    {
        // Hesap ve hekim kaydı birlikte oluşur; biri başarısızsa diğeri de geri alınır.
        await using var islem = await db.Database.BeginTransactionAsync();
        var eposta = f.Eposta.Trim();
        Veteriner? vet;
        if (f.Id == 0)
        {
            var hesap = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = f.AdSoyad.Trim() };
            var sonuc = await kullanicilar.CreateAsync(hesap, f.Sifre!);
            if (!sonuc.Succeeded) return new(0, sonuc.Errors.First().Description);
            await kullanicilar.AddToRoleAsync(hesap, Roller.Veteriner);
            vet = new Veteriner { KullaniciId = hesap.Id };
            db.Veterinerler.Add(vet);
        }
        else
        {
            vet = await GetirAsync(f.Id);
            if (vet is null) return Sonuc<int>.Hatali(Sonuc.Bulunamadi);
            vet.Kullanici.AdSoyad = f.AdSoyad.Trim();
            vet.Kullanici.UserName = vet.Kullanici.Email = eposta;
            var sonuc = await kullanicilar.UpdateAsync(vet.Kullanici);
            if (!sonuc.Succeeded) return new(0, sonuc.Errors.First().Description);
            if (!string.IsNullOrEmpty(f.Sifre))
            {
                var kod = await kullanicilar.GeneratePasswordResetTokenAsync(vet.Kullanici);
                await kullanicilar.ResetPasswordAsync(vet.Kullanici, kod, f.Sifre);
            }
        }
        vet.AdSoyad = f.AdSoyad.Trim();
        vet.Aktif = f.Aktif;
        vet.Uzmanliklar = await db.Uzmanliklar.Where(u => f.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        vet.Hizmetler = await db.Hizmetler.Where(h => f.HizmetIdleri.Contains(h.Id)).ToListAsync();
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return vet.Id;
    }

    public async Task<Sonuc> SilAsync(int id)
    {
        var vet = await GetirAsync(id);
        if (vet is null) return Sonuc.Bulunamadi;
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return new("Randevusu olan hekim silinemez. Bunun yerine randevuya kapatın.", HataTuru.Cakisma);
        await kullanicilar.DeleteAsync(vet.Kullanici); // hekim kaydı cascade ile silinir
        return Sonuc.Tamam;
    }

    // ---------- Müsaitlik ----------

    /// <summary>Admin her hekimin, hekim yalnızca kendi müsaitliğini yönetir.</summary>
    public Task<Veteriner?> MusaitlikIcinGetirAsync(int? veterinerId, IstekSahibi kim) =>
        kim.Admin
            ? Ayrintili.FirstOrDefaultAsync(v => v.Id == veterinerId)
            : Ayrintili.FirstOrDefaultAsync(v => v.KullaniciId == kim.Id && (veterinerId == null || v.Id == veterinerId));

    public async Task<Sonuc> MusaitlikEkleAsync(MusaitlikForm f, IstekSahibi kim)
    {
        var vet = await MusaitlikIcinGetirAsync(f.VeterinerId, kim);
        if (vet is null) return Sonuc.Bulunamadi;
        var (gun, bas, bit) = (f.Gun!.Value, f.Baslangic!.Value, f.Bitis!.Value);
        if (bas >= bit) return new("Bitiş saati başlangıçtan sonra olmalı.");
        var calisma = await db.CalismaSaatleri.FirstOrDefaultAsync(c => c.Gun == gun && c.Acik);
        if (calisma is null) return new("Klinik o gün kapalı.");
        if (bas < calisma.Acilis || bit > calisma.Kapanis)
            return new($"Klinik o gün {calisma.Acilis:HH:mm}-{calisma.Kapanis:HH:mm} arasında açık.");
        if (vet.Musaitlikler.Any(m => m.Gun == gun && bas < m.Bitis && m.Baslangic < bit))
            return new("Bu aralık var olan bir müsaitlikle çakışıyor.", HataTuru.Cakisma);
        vet.Musaitlikler.Add(new Musaitlik { Gun = gun, Baslangic = bas, Bitis = bit });
        await db.SaveChangesAsync();
        return Sonuc.Tamam;
    }

    /// <summary>Silinen kaydın hekim id'sini döndürür.</summary>
    public async Task<Sonuc<int>> MusaitlikSilAsync(int id, IstekSahibi kim)
    {
        var m = await db.Musaitlikler.FirstOrDefaultAsync(m => m.Id == id && (kim.Admin || m.Veteriner.KullaniciId == kim.Id));
        if (m is null) return Sonuc<int>.Hatali(Sonuc.Bulunamadi);
        db.Musaitlikler.Remove(m);
        await db.SaveChangesAsync();
        return m.VeterinerId;
    }
}
