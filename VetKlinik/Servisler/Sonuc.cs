namespace VetKlinik.Servisler;

public enum HataTuru { Gecersiz, Bulunamadi, Yasak, Cakisma }

/// <summary>
/// Servis işlemlerinin cevabı. Her katman bunu kendi diline çevirir:
/// MVC form hatasına, REST HTTP durum koduna, MCP araç hatasına.
/// </summary>
public record Sonuc(string? Hata = null, HataTuru Tur = HataTuru.Gecersiz)
{
    public bool Basarili => Hata is null;
    public static readonly Sonuc Tamam = new();
    public static readonly Sonuc Bulunamadi = new("Kayıt bulunamadı.", HataTuru.Bulunamadi);
}

public record Sonuc<T>(T? Deger, string? Hata = null, HataTuru Tur = HataTuru.Gecersiz) : Sonuc(Hata, Tur)
{
    public static implicit operator Sonuc<T>(T deger) => new(deger);
    public static Sonuc<T> Hatali(Sonuc s) => new(default, s.Hata, s.Tur);
}
