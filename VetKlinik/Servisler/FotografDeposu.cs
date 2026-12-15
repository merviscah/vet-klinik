namespace VetKlinik.Servisler;

/// <summary>
/// Fotoğraflar wwwroot dışında, App_Data/fotograflar altında durur. Böylece adresi bilen herkes değil,
/// yalnızca HayvanlarController.Fotograf'ın yetki verdiği kişi görebilir.
/// </summary>
public class FotografDeposu(IWebHostEnvironment ortam)
{
    private const long EnFazlaBayt = 2 * 1024 * 1024;
    private string Klasor => Path.Combine(ortam.ContentRootPath, "App_Data", "fotograflar");

    public async Task<Sonuc<string>> KaydetAsync(IFormFile dosya)
    {
        if (dosya.Length is 0 or > EnFazlaBayt) return new(null, "Fotoğraf en fazla 2 MB olabilir.");

        using var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek);
        var veri = bellek.ToArray();

        // Dosya adına ve uzantısına güvenilmez; tür, dosyanın ilk baytlarından anlaşılır.
        var uzanti = veri switch
        {
            [0xFF, 0xD8, 0xFF, ..] => ".jpg",
            [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
            _ => null
        };
        if (uzanti is null) return new(null, "Yalnızca JPG veya PNG fotoğraf yüklenebilir.");

        Directory.CreateDirectory(Klasor);
        var ad = $"{Guid.NewGuid():N}{uzanti}";
        await File.WriteAllBytesAsync(Path.Combine(Klasor, ad), veri);
        return ad;
    }

    public (string Yol, string Tip)? Bul(string? ad)
    {
        if (ad is null) return null;
        var yol = Path.Combine(Klasor, ad);
        return File.Exists(yol) ? (yol, ad.EndsWith(".png") ? "image/png" : "image/jpeg") : null;
    }

    public void Sil(string? ad)
    {
        if (ad is not null) File.Delete(Path.Combine(Klasor, ad));
    }
}
