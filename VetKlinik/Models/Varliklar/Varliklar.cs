using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models.Varliklar;

public class Kullanici : IdentityUser
{
    [MaxLength(100)] public string AdSoyad { get; set; } = "";
    public List<EvcilHayvan> Hayvanlar { get; set; } = [];
}

/// <summary>Sistem tek klinikle çalışır; tabloda tek satır bulunur.</summary>
public class Klinik
{
    public int Id { get; set; }
    [MaxLength(100)] public string Ad { get; set; } = "";
    [MaxLength(250)] public string Adres { get; set; } = "";
    [MaxLength(20)] public string Telefon { get; set; } = "";
    public List<CalismaSaati> CalismaSaatleri { get; set; } = [];
}

public class CalismaSaati
{
    public int Id { get; set; }
    public int KlinikId { get; set; }
    public DayOfWeek Gun { get; set; }
    public bool Acik { get; set; }
    public TimeOnly Acilis { get; set; }
    public TimeOnly Kapanis { get; set; }
}

public class Hizmet
{
    public int Id { get; set; }
    [MaxLength(100)] public string Ad { get; set; } = "";
    public HizmetTuru Tur { get; set; }
    [MaxLength(500)] public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; } = true;
    public List<Veteriner> Veterinerler { get; set; } = [];
}

public class Uzmanlik
{
    public int Id { get; set; }
    [MaxLength(60)] public string Ad { get; set; } = "";
    public List<Veteriner> Veterinerler { get; set; } = [];
}

public class Veteriner
{
    public int Id { get; set; }
    /// <summary>Hekimin giriş yaptığı Identity hesabı.</summary>
    public string KullaniciId { get; set; } = "";
    public Kullanici Kullanici { get; set; } = null!;
    [MaxLength(100)] public string AdSoyad { get; set; } = "";
    public bool Aktif { get; set; } = true;
    public List<Uzmanlik> Uzmanliklar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<Musaitlik> Musaitlikler { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}

/// <summary>Hekimin haftanın bir gününde randevu kabul ettiği saat aralığı.</summary>
public class Musaitlik
{
    public int Id { get; set; }
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;
    public DayOfWeek Gun { get; set; }
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

public class EvcilHayvan
{
    public int Id { get; set; }
    public string SahipId { get; set; } = "";
    public Kullanici Sahip { get; set; } = null!;
    [MaxLength(50)] public string Ad { get; set; } = "";
    public HayvanTuru Tur { get; set; }
    [MaxLength(60)] public string Irk { get; set; } = "";
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    [MaxLength(60)] public string? FotografDosyasi { get; set; }
    public List<AsiKaydi> Asilar { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    [MaxLength(80)] public string AsiAdi { get; set; } = "";
    public DateOnly YapildigiTarih { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public class Randevu
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;
    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;
    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public DateTime Baslangic { get; set; }
    /// <summary>Baslangic + SureDakika. Çakışma sorgusu SQL'de yapılabilsin diye saklanır.</summary>
    public DateTime Bitis { get; set; }

    // Hizmetin süresi veya ücreti sonradan değişse bile eski randevu bozulmasın diye kopyalanır.
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;
    [MaxLength(500)] public string? SahipNotu { get; set; }
    [MaxLength(300)] public string? RedNedeni { get; set; }
    [MaxLength(2000)] public string? MuayeneNotu { get; set; }
    public DateTime OlusturulmaTarihi { get; set; }
}

/// <summary>MCP ve REST istemcilerinin kullandığı kişisel anahtar. Anahtarın kendisi değil özeti saklanır.</summary>
public class ErisimAnahtari
{
    public int Id { get; set; }
    public string KullaniciId { get; set; } = "";
    public Kullanici Kullanici { get; set; } = null!;
    [MaxLength(60)] public string Ad { get; set; } = "";
    [MaxLength(64)] public string AnahtarOzeti { get; set; } = "";
    public DateTime OlusturulmaTarihi { get; set; }
    public DateTime SonGecerlilik { get; set; }
}
