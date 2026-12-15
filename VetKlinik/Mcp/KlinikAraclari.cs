using System.ComponentModel;
using System.Security.Claims;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Guvenlik;
using VetKlinik.Models.Dto;
using VetKlinik.Servisler;

namespace VetKlinik.Mcp;

/// <summary>
/// Yapay zekâ asistanının çağırabildiği araçlar. Burada iş kuralı yoktur; hepsi servislere sorar.
/// "user" parametresini istemci göndermez: SDK onu erişim anahtarının sahibinden doldurur.
/// </summary>
[McpServerToolType]
public class KlinikAraclari(KlinikServisi klinik, HayvanServisi hayvanlar, RandevuServisi randevular)
{
    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri id, süre ve ücretleriyle listeler. Diğer araçların istediği hizmetId buradan alınır.")]
    public async Task<List<HizmetDto>> HizmetleriListele() =>
        (await klinik.HizmetlerAsync()).Select(KlinikServisi.DtoYap).ToList();

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanlarını listeler.")]
    public async Task<List<HayvanDto>> Hayvanlarim(ClaimsPrincipal user) =>
        (await hayvanlar.ListeleAsync(IstekSahibi.Olustur(user))).Select(HayvanServisi.DtoYap).ToList();

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet için verilen günde boş olan hekimleri ve randevu başlangıç saatlerini listeler. Boş liste, o gün yer olmadığını gösterir.")]
    public async Task<List<UygunHekimDto>> UygunSaatler(
        [Description("Hizmetin id'si (hizmetleri_listele aracından)")] int hizmetId,
        [Description("Gün, YYYY-AA-GG biçiminde. Örnek: 2027-01-04")] DateOnly tarih) =>
        Ac(await randevular.UygunHekimlerAsync(hizmetId, tarih));

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Kullanıcının evcil hayvanının geçmiş, yaklaşan ve geciken aşılarını döner.")]
    public async Task<List<AsiTakvimiDto>> AsiTakvimi(ClaimsPrincipal user,
        [Description("Hayvanın adı. Örnek: Pamuk")] string hayvanAdi)
    {
        var bulunan = await hayvanlar.AdaGoreBulAsync(hayvanAdi, IstekSahibi.Olustur(user));
        if (bulunan.Count == 0) throw new McpException($"\"{hayvanAdi}\" adında bir evcil hayvanınız yok.");
        return bulunan.Select(HayvanServisi.TakvimYap).ToList();
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının randevularını durumlarıyla birlikte, yeniden eskiye listeler.")]
    public async Task<List<RandevuDto>> Randevularim(ClaimsPrincipal user) =>
        (await randevular.ListeleAsync(IstekSahibi.Olustur(user))).Select(RandevuServisi.DtoYap).ToList();

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
    [Description("\"Bekliyor\" durumunda yeni randevu oluşturur; klinik sonra onaylar veya reddeder. Saat uygun değilse nedenini açıklar. Önce uygun_saatler ile boş saat bulun ve kullanıcının onayını alın.")]
    public async Task<RandevuDto> RandevuOlustur(ClaimsPrincipal user,
        [Description("Hayvanın id'si (hayvanlarim aracından)")] int hayvanId,
        [Description("Hizmetin id'si")] int hizmetId,
        [Description("Hekimin id'si (uygun_saatler aracından)")] int veterinerId,
        [Description("Gün, YYYY-AA-GG biçiminde")] DateOnly tarih,
        [Description("Başlangıç saati, SS:DD biçiminde. Örnek: 10:30")] TimeOnly saat,
        [Description("Hekime iletilecek not")] string? not = null)
    {
        if (not?.Length > 500) throw new McpException("Not en fazla 500 karakter olabilir.");
        return RandevuServisi.DtoYap(Ac(await randevular.OlusturAsync(
            IstekSahibi.Olustur(user), hayvanId, hizmetId, veterinerId, tarih.ToDateTime(saat), not)));
    }

    /// <summary>Servis hata döndürdüyse asistanın okuyabileceği araç hatasına çevirir.</summary>
    private static T Ac<T>(Sonuc<T> sonuc) => sonuc.Basarili ? sonuc.Deger! : throw new McpException(sonuc.Hata!);
}
