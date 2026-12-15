using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Varliklar;
using VetKlinik.Veri;

namespace VetKlinik.Servisler;

/// <summary>MCP ve REST istemcileri için kişisel erişim anahtarları.</summary>
public class AnahtarServisi(VetContext db)
{
    public const int GecerlilikGun = 90;

    public Task<List<ErisimAnahtari>> ListeleAsync(string kullaniciId) =>
        db.ErisimAnahtarlari.AsNoTracking().Where(a => a.KullaniciId == kullaniciId).OrderByDescending(a => a.Id).ToListAsync();

    /// <summary>Anahtarın açık hâli yalnızca burada, bir kez döner. Veritabanına SHA-256 özeti yazılır.</summary>
    public async Task<string> OlusturAsync(string kullaniciId, string ad)
    {
        var anahtar = "vk_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        db.ErisimAnahtarlari.Add(new ErisimAnahtari
        {
            KullaniciId = kullaniciId, Ad = ad, AnahtarOzeti = Ozet(anahtar),
            OlusturulmaTarihi = DateTime.Now, SonGecerlilik = DateTime.Now.AddDays(GecerlilikGun)
        });
        await db.SaveChangesAsync();
        return anahtar;
    }

    public Task<Kullanici?> SahibiniBulAsync(string anahtar)
    {
        var ozet = Ozet(anahtar);
        return db.ErisimAnahtarlari.Where(a => a.AnahtarOzeti == ozet && a.SonGecerlilik > DateTime.Now)
            .Select(a => a.Kullanici).FirstOrDefaultAsync();
    }

    public Task SilAsync(int id, string kullaniciId) =>
        db.ErisimAnahtarlari.Where(a => a.Id == id && a.KullaniciId == kullaniciId).ExecuteDeleteAsync();

    private static string Ozet(string anahtar) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
}
