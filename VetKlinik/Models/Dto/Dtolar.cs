using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models.Dto;

// REST API ve MCP araçlarının dışarıya verdiği tipler. Entity'ler hiçbir zaman doğrudan dönmez.

public record HizmetDto(int Id, string Ad, string Tur, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, List<string> Uzmanliklar, List<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string AdSoyad, List<string> Uzmanliklar, List<string> Saatler);

public record HayvanDto(int Id, string Ad, string Tur, string Irk, DateOnly DogumTarihi, decimal Kilo);

public record AsiDto(string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan, List<AsiDto> Geciken);

public record RandevuDto(int Id, string HayvanAdi, string Hizmet, string Veteriner, DateTime Baslangic, DateTime Bitis,
    int SureDakika, decimal Ucret, string Durum, string? RedNedeni, string? MuayeneNotu);

public record HizmetRaporDto(int HizmetId, string Hizmet, string Tur, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public class RandevuIstekDto
{
    [Required(ErrorMessage = "hayvanId gerekli.")] public int? HayvanId { get; set; }
    [Required(ErrorMessage = "hizmetId gerekli.")] public int? HizmetId { get; set; }
    [Required(ErrorMessage = "veterinerId gerekli.")] public int? VeterinerId { get; set; }
    [Required(ErrorMessage = "baslangic gerekli (ör. 2027-01-04T10:00).")] public DateTime? Baslangic { get; set; }
    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")] public string? Not { get; set; }
}
