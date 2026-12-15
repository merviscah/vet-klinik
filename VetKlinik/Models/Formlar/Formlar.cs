using System.ComponentModel.DataAnnotations;
using VetKlinik.Dogrulama;
using VetKlinik.Models.Varliklar;

namespace VetKlinik.Models.Formlar;

// Formlar entity'lerden ayrıdır: kullanıcı, formda olmayan bir alanı (ör. SahipId, Durum) istekle değiştiremez.

public class KayitForm
{
    [Display(Name = "Ad soyad"), Required(ErrorMessage = "Ad soyad gerekli."), StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalı.")]
    public string AdSoyad { get; set; } = "";
    [Display(Name = "E-posta"), Required(ErrorMessage = "E-posta gerekli."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Eposta { get; set; } = "";
    [Display(Name = "Telefon"), Required(ErrorMessage = "Telefon gerekli."), RegularExpression(@"^0\d{10}$", ErrorMessage = "Telefonu 05551112233 biçiminde yazın.")]
    public string Telefon { get; set; } = "";
    [Display(Name = "Şifre"), DataType(DataType.Password), Required(ErrorMessage = "Şifre gerekli."), StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalı.")]
    public string Sifre { get; set; } = "";
    [Display(Name = "Şifre (tekrar)"), DataType(DataType.Password), Required(ErrorMessage = "Şifreyi tekrar yazın."), Compare(nameof(Sifre), ErrorMessage = "Şifreler aynı değil.")]
    public string SifreTekrar { get; set; } = "";
}

public class GirisForm
{
    [Display(Name = "E-posta"), Required(ErrorMessage = "E-posta gerekli."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Eposta { get; set; } = "";
    [Display(Name = "Şifre"), DataType(DataType.Password), Required(ErrorMessage = "Şifre gerekli.")]
    public string Sifre { get; set; } = "";
    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
    public string? ReturnUrl { get; set; }
}

public class HizmetForm
{
    public int Id { get; set; }
    [Display(Name = "Hizmet adı"), Required(ErrorMessage = "Hizmet adı gerekli."), StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    public string Ad { get; set; } = "";
    [Display(Name = "Tür"), Required(ErrorMessage = "Tür seçin."), EnumDataType(typeof(HizmetTuru), ErrorMessage = "Geçerli bir tür seçin.")]
    public HizmetTuru? Tur { get; set; }
    [Display(Name = "Açıklama"), StringLength(500, ErrorMessage = "En fazla 500 karakter.")]
    public string? Aciklama { get; set; }
    [Display(Name = "Süre (dakika)"), Required(ErrorMessage = "Süre gerekli."), Range(5, 480, ErrorMessage = "Süre 5-480 dakika olmalı.")]
    public int? SureDakika { get; set; }
    [Display(Name = "Ücret (₺)"), Required(ErrorMessage = "Ücret gerekli."), Range(0.0, 100000.0, ErrorMessage = "Ücret 0-100.000 ₺ olmalı.")]
    public decimal? Ucret { get; set; }
    [Display(Name = "Randevuya açık")]
    public bool Aktif { get; set; } = true;
}

public class UzmanlikForm
{
    public int Id { get; set; }
    [Display(Name = "Uzmanlık alanı"), Required(ErrorMessage = "Ad gerekli."), StringLength(60, ErrorMessage = "En fazla 60 karakter.")]
    public string Ad { get; set; } = "";
}

public class VeterinerForm : IValidatableObject
{
    public int Id { get; set; }
    [Display(Name = "Ad soyad"), Required(ErrorMessage = "Ad soyad gerekli."), StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalı.")]
    public string AdSoyad { get; set; } = "";
    [Display(Name = "E-posta (giriş için)"), Required(ErrorMessage = "E-posta gerekli."), EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    public string Eposta { get; set; } = "";
    [Display(Name = "Şifre"), DataType(DataType.Password), StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalı.")]
    public string? Sifre { get; set; }
    [Display(Name = "Randevu kabul ediyor")]
    public bool Aktif { get; set; } = true;
    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext _)
    {
        if (Id == 0 && string.IsNullOrEmpty(Sifre))
            yield return new ValidationResult("Yeni hekim için şifre gerekli.", [nameof(Sifre)]);
    }
}

public class MusaitlikForm
{
    public int VeterinerId { get; set; }
    [Display(Name = "Gün"), Required(ErrorMessage = "Gün seçin."), EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek? Gun { get; set; }
    [Display(Name = "Başlangıç"), Required(ErrorMessage = "Başlangıç gerekli.")]
    public TimeOnly? Baslangic { get; set; }
    [Display(Name = "Bitiş"), Required(ErrorMessage = "Bitiş gerekli.")]
    public TimeOnly? Bitis { get; set; }
}

public class KlinikForm
{
    [Display(Name = "Klinik adı"), Required(ErrorMessage = "Klinik adı gerekli."), StringLength(100)]
    public string Ad { get; set; } = "";
    [Display(Name = "Adres"), Required(ErrorMessage = "Adres gerekli."), StringLength(250)]
    public string Adres { get; set; } = "";
    [Display(Name = "Telefon"), Required(ErrorMessage = "Telefon gerekli."), StringLength(20)]
    public string Telefon { get; set; } = "";
    public List<GunForm> Gunler { get; set; } = [];
}

public class GunForm
{
    public DayOfWeek Gun { get; set; }
    public bool Acik { get; set; }
    [Required(ErrorMessage = "Açılış saati gerekli.")] public TimeOnly? Acilis { get; set; }
    [Required(ErrorMessage = "Kapanış saati gerekli.")] public TimeOnly? Kapanis { get; set; }
}

public class HayvanForm
{
    public int Id { get; set; }
    /// <summary>Yalnızca Admin yeni kayıt açarken kullanılır; üyeden gelen değer yok sayılır.</summary>
    [Display(Name = "Sahibi")] public string? SahipId { get; set; }
    [Display(Name = "Adı"), Required(ErrorMessage = "Ad gerekli."), StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
    public string Ad { get; set; } = "";
    [Display(Name = "Türü"), Required(ErrorMessage = "Tür seçin."), EnumDataType(typeof(HayvanTuru), ErrorMessage = "Geçerli bir tür seçin.")]
    public HayvanTuru? Tur { get; set; }
    [Display(Name = "Irkı"), Required(ErrorMessage = "Irk gerekli (bilinmiyorsa \"Melez\" yazın)."), StringLength(60, ErrorMessage = "En fazla 60 karakter.")]
    public string Irk { get; set; } = "";
    [Display(Name = "Doğum tarihi"), Required(ErrorMessage = "Doğum tarihi gerekli."), GelecekOlamaz(ErrorMessage = "Doğum tarihi gelecekte olamaz.")]
    public DateOnly? DogumTarihi { get; set; }
    [Display(Name = "Kilo (kg)"), Required(ErrorMessage = "Kilo gerekli."), Range(0.01, 500.0, ErrorMessage = "Kilo 0,01-500 kg olmalı.")]
    public decimal? Kilo { get; set; }
    [Display(Name = "Fotoğraf (isteğe bağlı)")]
    public IFormFile? Fotograf { get; set; }
}

public class AsiForm
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    [Display(Name = "Aşı adı"), Required(ErrorMessage = "Aşı adı gerekli."), StringLength(80, ErrorMessage = "En fazla 80 karakter.")]
    public string AsiAdi { get; set; } = "";
    [Display(Name = "Yapıldığı tarih"), Required(ErrorMessage = "Tarih gerekli."), GelecekOlamaz(ErrorMessage = "Yapıldığı tarih gelecekte olamaz.")]
    public DateOnly? YapildigiTarih { get; set; }
    [Display(Name = "Sonraki doz tarihi"), SonraOlmali(nameof(YapildigiTarih), ErrorMessage = "Sonraki doz, yapıldığı tarihten sonra olmalı.")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}

public class RandevuForm
{
    public int Id { get; set; }
    [Display(Name = "Evcil hayvan"), Required(ErrorMessage = "Evcil hayvan seçin.")]
    public int? EvcilHayvanId { get; set; }
    [Display(Name = "Hizmet"), Required(ErrorMessage = "Hizmet seçin.")]
    public int? HizmetId { get; set; }
    [Display(Name = "Tarih"), Required(ErrorMessage = "Tarih seçin.")]
    public DateOnly? Tarih { get; set; }
    [Required(ErrorMessage = "Listeden bir hekim ve saat seçin.")]
    public int? VeterinerId { get; set; }
    [Required(ErrorMessage = "Listeden bir hekim ve saat seçin.")]
    public TimeOnly? Saat { get; set; }
    [Display(Name = "Notunuz (isteğe bağlı)"), StringLength(500, ErrorMessage = "En fazla 500 karakter.")]
    public string? SahipNotu { get; set; }
}
