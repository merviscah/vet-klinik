using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Varliklar;

namespace VetKlinik.Veri;

/// <summary>Uygulama ilk açıldığında migration'ları uygular, rolleri, Admin'i ve örnek verileri ekler.</summary>
public static class IlkVeri
{
    public static async Task HazirlaAsync(IServiceProvider servisler)
    {
        using var kapsam = servisler.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<VetContext>();
        var kullanicilar = kapsam.ServiceProvider.GetRequiredService<UserManager<Kullanici>>();
        var roller = kapsam.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.MigrateAsync();
        if (await db.Klinikler.AnyAsync()) return;

        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            await roller.CreateAsync(new IdentityRole(rol));

        async Task<Kullanici> Hesap(string eposta, string ad, string sifre, string rol)
        {
            var k = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = ad, PhoneNumber = "05550000000" };
            var sonuc = await kullanicilar.CreateAsync(k, sifre);
            if (!sonuc.Succeeded) throw new InvalidOperationException(sonuc.Errors.First().Description);
            await kullanicilar.AddToRoleAsync(k, rol);
            return k;
        }

        await Hesap("b221200023@sakarya.edu.tr", "Klinik Yöneticisi", "sau", Roller.Admin); // ödevde istenen hesap
        var selin = await Hesap("selin@vetklinik.test", "Selin Aydın", "Vet123!", Roller.Veteriner);
        var mert = await Hesap("mert@vetklinik.test", "Mert Kaya", "Vet123!", Roller.Veteriner);
        var derya = await Hesap("derya@vetklinik.test", "Derya Öztürk", "Vet123!", Roller.Veteriner);
        var elif = await Hesap("elif@vetklinik.test", "Elif Demir", "Uye123!", Roller.Uye);
        var can = await Hesap("can@vetklinik.test", "Can Yıldız", "Uye123!", Roller.Uye);

        db.Klinikler.Add(new Klinik
        {
            Ad = "Serdivan Veteriner Kliniği", Adres = "Örnek Mah. Göl Cad. No: 12, Serdivan / Sakarya", Telefon = "0264 000 00 00",
            CalismaSaatleri = Enum.GetValues<DayOfWeek>().Select(g => new CalismaSaati
            {
                Gun = g, Acik = g != DayOfWeek.Sunday, Acilis = new(9, 0),
                Kapanis = g == DayOfWeek.Saturday ? new(14, 0) : new(18, 0)
            }).ToList()
        });

        Hizmet H(string ad, HizmetTuru tur, int dk, decimal ucret, string aciklama) =>
            new() { Ad = ad, Tur = tur, SureDakika = dk, Ucret = ucret, Aciklama = aciklama };
        var muayene = H("Genel muayene", HizmetTuru.Muayene, 30, 750, "Fiziksel muayene, kilo ve ateş takibi.");
        var deri = H("Deri muayenesi", HizmetTuru.Muayene, 45, 950, "Kaşıntı, tüy dökülmesi ve alerji değerlendirmesi.");
        var asi = H("Aşı uygulaması", HizmetTuru.Asi, 15, 600, "Aşı öncesi kısa kontrol ve uygulama.");
        var kisir = H("Kısırlaştırma", HizmetTuru.Kisirlastirma, 120, 4500, "Operasyon ve uyanma takibi. 12 saat aç getirilmeli.");
        var dis = H("Diş temizliği", HizmetTuru.DisTemizligi, 60, 2200, "Ultrasonik taş temizliği ve cila.");
        var tiras = H("Tıraş ve bakım", HizmetTuru.TirasBakim, 90, 1100, "Banyo, tıraş, tırnak ve kulak bakımı.");
        db.Hizmetler.AddRange(muayene, deri, asi, kisir, dis, tiras);

        var kucuk = new Uzmanlik { Ad = "Küçük hayvan" };
        var egzotik = new Uzmanlik { Ad = "Egzotik hayvan" };
        var cerrahi = new Uzmanlik { Ad = "Cerrahi" };
        var dermatoloji = new Uzmanlik { Ad = "Dermatoloji" };
        db.Uzmanliklar.AddRange(kucuk, egzotik, cerrahi, dermatoloji);

        List<Musaitlik> Saatler(params (DayOfWeek Gun, int Bas, int Bit)[] s) =>
            s.Select(x => new Musaitlik { Gun = x.Gun, Baslangic = new(x.Bas, 0), Bitis = new(x.Bit, 0) }).ToList();
        DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

        var vSelin = new Veteriner
        {
            Kullanici = selin, AdSoyad = selin.AdSoyad, Uzmanliklar = [kucuk, dermatoloji], Hizmetler = [muayene, deri, asi, tiras],
            Musaitlikler = Saatler([.. haftaIci.SelectMany(g => new[] { (g, 9, 12), (g, 13, 17) }), (DayOfWeek.Saturday, 9, 14)])
        };
        var vMert = new Veteriner
        {
            Kullanici = mert, AdSoyad = mert.AdSoyad, Uzmanliklar = [cerrahi, kucuk], Hizmetler = [muayene, kisir, dis],
            Musaitlikler = Saatler([.. haftaIci.Select(g => (g, 10, 18))])
        };
        var vDerya = new Veteriner
        {
            Kullanici = derya, AdSoyad = derya.AdSoyad, Uzmanliklar = [egzotik], Hizmetler = [muayene, asi],
            Musaitlikler = Saatler((DayOfWeek.Tuesday, 9, 13), (DayOfWeek.Thursday, 9, 13), (DayOfWeek.Saturday, 10, 14))
        };
        db.Veterinerler.AddRange(vSelin, vMert, vDerya);

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var pamuk = new EvcilHayvan { Sahip = elif, Ad = "Pamuk", Tur = HayvanTuru.Kedi, Irk = "Ankara kedisi", DogumTarihi = bugun.AddYears(-3).AddDays(-40), Kilo = 4.2m };
        var karabas = new EvcilHayvan { Sahip = elif, Ad = "Karabaş", Tur = HayvanTuru.Kopek, Irk = "Kangal melezi", DogumTarihi = bugun.AddYears(-5).AddDays(-100), Kilo = 38.5m };
        var limon = new EvcilHayvan { Sahip = can, Ad = "Limon", Tur = HayvanTuru.Kus, Irk = "Sultan papağanı", DogumTarihi = bugun.AddYears(-2), Kilo = 0.09m };
        pamuk.Asilar =
        [
            new() { AsiAdi = "Karma aşı", YapildigiTarih = bugun.AddDays(-710), SonrakiDozTarihi = bugun.AddDays(-345) },
            new() { AsiAdi = "Karma aşı", YapildigiTarih = bugun.AddDays(-344), SonrakiDozTarihi = bugun.AddDays(21) },
            new() { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddDays(-150), SonrakiDozTarihi = bugun.AddDays(215) }
        ];
        karabas.Asilar = [new() { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddDays(-380), SonrakiDozTarihi = bugun.AddDays(-15) }];
        db.EvcilHayvanlar.AddRange(pamuk, karabas, limon);

        // Örnek randevular: bugünden geriye/ileriye doğru istenen haftanın günü bulunur.
        DateTime Gun(DayOfWeek gun, int hafta, int saat)
        {
            var fark = ((int)gun - (int)DateTime.Today.DayOfWeek + 7) % 7;
            return DateTime.Today.AddDays(fark + 7 * hafta).AddHours(saat);
        }
        Randevu R(EvcilHayvan h, Hizmet hz, Veteriner v, DateTime bas, RandevuDurumu durum, string? not = null) => new()
        {
            EvcilHayvan = h, Hizmet = hz, Veteriner = v, Baslangic = bas, Bitis = bas.AddMinutes(hz.SureDakika),
            SureDakika = hz.SureDakika, Ucret = hz.Ucret, Durum = durum, MuayeneNotu = not, OlusturulmaTarihi = bas.AddDays(-5)
        };
        db.Randevular.AddRange(
            R(pamuk, muayene, vSelin, Gun(DayOfWeek.Monday, -4, 10), RandevuDurumu.Tamamlandi, "Genel durumu iyi. Diş taşı başlangıcı var, altı ay sonra kontrol."),
            R(pamuk, asi, vSelin, Gun(DayOfWeek.Wednesday, -3, 11), RandevuDurumu.Tamamlandi, "Aşı uygulandı, reaksiyon görülmedi."),
            R(karabas, dis, vMert, Gun(DayOfWeek.Thursday, -3, 14), RandevuDurumu.Tamamlandi, "Taş temizliği yapıldı. İki gün yumuşak mama."),
            R(limon, muayene, vDerya, Gun(DayOfWeek.Tuesday, -2, 10), RandevuDurumu.Tamamlandi, "Tüy yolma davranışı stres kaynaklı. Kafes yeri değiştirilecek."),
            R(karabas, muayene, vSelin, Gun(DayOfWeek.Monday, -2, 14), RandevuDurumu.Onaylandi), // muayene notu bekliyor
            R(pamuk, deri, vSelin, Gun(DayOfWeek.Monday, 1, 10), RandevuDurumu.Bekliyor),
            R(limon, muayene, vDerya, Gun(DayOfWeek.Thursday, 1, 10), RandevuDurumu.Onaylandi));
        await db.SaveChangesAsync();
    }
}
