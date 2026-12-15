# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci numarası** | B221200023 |
| **Adı soyadı** | Merve Cahyir |
| **Ders grubu** | A |
| **GitHub bağlantısı** | https://github.com/merviscah/vet-klinik |

Web Programlama dersi, 2026-2027 Güz dönemi proje ödevi.

## Proje hakkında

Tek bir veteriner kliniğinin hizmetlerini, hekimlerini, evcil hayvan ve aşı kayıtlarını ve randevularını yöneten bir ASP.NET Core MVC uygulamasıdır. Aynı işlevler REST API ve MCP sunucusu üzerinden de kullanılabilir; hayvan sahibi bir yapay zekâ asistanına "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda asistan cevabı bu uygulamadan alır.

| Rol | Yapabildikleri |
|---|---|
| **Üye** | Kendi hayvanlarını kaydeder, randevu alır, değiştirir, iptal eder; aşı takvimini ve muayene notlarını görür |
| **Veteriner** | Kendi randevularını onaylar veya reddeder, muayene notu yazar, hastalarının aşılarını işler, müsaitlik saatlerini düzenler |
| **Admin** | Klinik bilgisi, çalışma saatleri, hizmet, hekim ve uzmanlıkları yönetir; bütün randevu ve hayvanları görür; ciro raporunu alır |

**Teknolojiler:** .NET 10, ASP.NET Core MVC, C#, EF Core 10 (Code First, Migration), SQLite, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, jQuery, jQuery Validation.

## Çalıştırma

.NET 10 SDK yeterlidir. Veritabanı ilk açılışta migration ile oluşur ve örnek verilerle dolar.

```bash
cd VetKlinik
dotnet run
```

Adres: http://localhost:5182

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b221200023@sakarya.edu.tr | sau |
| Veteriner | selin@vetklinik.test, mert@vetklinik.test, derya@vetklinik.test | Vet123! |
| Üye | elif@vetklinik.test, can@vetklinik.test | Uye123! |

Örnek verilere dönmek için uygulamayı durdurup `VetKlinik/App_Data` klasörünü silmek yeterlidir.

## Mimari

```mermaid
flowchart LR
    A[Tarayıcı] --> B[MVC Controller]
    A -->|jQuery| C[REST API]
    D[Yapay zekâ asistanı] --> E[MCP araçları]
    B --> S[Servis katmanı<br/>iş kuralları ve yetki]
    C --> S
    E --> S
    S --> V[(EF Core / SQLite)]
```

İş kuralları yalnızca `Servisler/` klasöründedir. Servisler sonucu `Sonuc` tipiyle döndürür; MVC bunu form hatasına, REST HTTP durum koduna, MCP ise araç hatasına çevirir.

| Klasör | İçerik |
|---|---|
| `Models/Varliklar`, `Models/Formlar`, `Models/Dto` | Entity'ler, form modelleri (validation), API ve MCP'nin döndürdüğü tipler |
| `Veri` | `VetContext`, migration'lar, örnek veri |
| `Servisler` | İş kuralları |
| `Controllers`, `Areas/Admin` | MVC sayfaları ve Admin paneli |
| `Controllers/Api` | REST API |
| `Mcp` | MCP araçları |
| `Guvenlik`, `Dogrulama` | Roller, erişim anahtarı doğrulaması, özel validation kuralları |

## Veritabanı modeli

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI ||--o| VETERINER : "giriş hesabı"
    KULLANICI ||--o{ ERISIM_ANAHTARI : "oluşturur"
    KLINIK ||--|{ CALISMA_SAATI : "açıktır"
    VETERINER }o--o{ UZMANLIK : "uzmanıdır"
    VETERINER }o--o{ HIZMET : "verir"
    VETERINER ||--o{ MUSAITLIK : "müsaittir"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşılanır"
    EVCIL_HAYVAN ||--o{ RANDEVU : "için alınır"
    HIZMET ||--o{ RANDEVU : "konusudur"
    VETERINER ||--o{ RANDEVU : "bakar"

    KULLANICI { string Id PK
        string AdSoyad
        string Email }
    KLINIK { int Id PK
        string Ad
        string Adres
        string Telefon }
    CALISMA_SAATI { int Id PK
        int KlinikId FK
        int Gun
        bool Acik
        time Acilis
        time Kapanis }
    HIZMET { int Id PK
        string Ad
        int Tur
        int SureDakika
        decimal Ucret
        bool Aktif }
    UZMANLIK { int Id PK
        string Ad }
    VETERINER { int Id PK
        string KullaniciId FK
        string AdSoyad
        bool Aktif }
    MUSAITLIK { int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis }
    EVCIL_HAYVAN { int Id PK
        string SahipId FK
        string Ad
        int Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografDosyasi }
    ASI_KAYDI { int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi }
    RANDEVU { int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string RedNedeni
        string MuayeneNotu }
    ERISIM_ANAHTARI { int Id PK
        string KullaniciId FK
        string AnahtarOzeti
        datetime SonGecerlilik }
```

- Süre ve ücret randevuya kopyalanır; hizmetin ücreti değişse de eski randevu ve rapor değişmez.
- Randevusu olan hayvan, hizmet ve hekim silinemez (`DeleteBehavior.Restrict`). Hizmet ve hekim bunun yerine randevuya kapatılır.
- Tablodakilerin yanında Identity'nin rol ve oturum tabloları bulunur.

## Randevu kuralları

Randevu ancak şu koşulların hepsi sağlanırsa oluşur; sağlanmazsa kullanıcı nedenini görür:

1. Hayvan, randevuyu alan üyeye aittir.
2. Hekim seçilen hizmeti verir.
3. Saat geçmişte değildir.
4. Randevunun tamamı, hizmet süresi dahil, kliniğin çalışma saatleri ve hekimin müsaitliği içindedir.
5. Hekimin ve hayvanın başka bir randevusuyla çakışmaz: `yeni.Baslangic < eski.Bitis && eski.Baslangic < yeni.Bitis`

Kontrol ve kayıt aynı transaction içindedir; aynı saate aynı anda gelen iki istekten yalnızca biri kabul edilir.

```mermaid
stateDiagram-v2
    [*] --> Bekliyor
    Bekliyor --> Onaylandı: hekim veya Admin
    Bekliyor --> Reddedildi: hekim veya Admin, nedeniyle
    Onaylandı --> Tamamlandı: hekim muayene notu yazar
    Bekliyor --> İptal: üye veya Admin
    Onaylandı --> İptal: üye veya Admin
    Onaylandı --> Bekliyor: üye saati değiştirir
```

## Yetkilendirme

- Sayfalar `[Authorize(Roles = ...)]` ile rollere ayrılmıştır. Üye kaydında rol formdan alınmaz, her zaman `Uye` verilir.
- Kayıt bazında yetki servislerdeki `Gorunur(kim)` sorgusundadır. Üye adres çubuğunda id değiştirirse kayıt hiç bulunmaz ve 404 döner.
- Fotoğraflar `wwwroot` dışında durur ve yalnızca hayvanı görebilen kişiye gönderilir.
- Formlar entity yerine ayrı modeller kullanır; istekle `SahipId` veya `Durum` değiştirilemez.
- Admin şifresi ödevde `sau` olarak verildiği için Identity alt sınırı 3 karakterdir. Üye kaydı en az 6 karakter ister.

## REST API

| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Herkes | Hekimler, uzmanlığa ve hizmete göre süzülür |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | O gün uygun hekimler ve boş saatleri |
| GET | `/api/hayvanlar` | Giriş | Görülebilen hayvanlar |
| GET | `/api/hayvanlar/{id}/asilar` | Giriş | Geçmiş, yaklaşan ve geciken aşılar |
| GET | `/api/randevular?durum=&ilk=&son=` | Giriş | Randevular, duruma ve tarihe göre süzülür |
| GET | `/api/randevular/{id}` | Giriş | Tek randevu |
| POST | `/api/randevular` | Giriş | Randevu oluşturur |
| GET | `/api/raporlar/hizmetler?ilk=&son=` | Admin | Hizmete göre randevu sayısı ve ciro |

Durum kodları: 200, 201, 400 (geçersiz istek), 401 (giriş yok), 403 (rol uygun değil), 404 (kayıt yok veya başkasının), 409 (saat çakışması). Korunan uçlar site çerezini veya `Authorization: Bearer vk_...` anahtarını kabul eder. Randevu alma sayfası ve Admin raporu verisini bu API'den alır.

**Örnek istek**

```http
POST /api/randevular
Authorization: Bearer vk_...
Content-Type: application/json

{ "hayvanId": 2, "hizmetId": 1, "veterinerId": 2, "baslangic": "2027-01-04T10:00" }
```

**Cevap**

```http
HTTP/1.1 201 Created
Location: http://localhost:5182/api/randevular/10

{
  "id": 10, "hayvanAdi": "Karabaş", "hizmet": "Genel muayene", "veteriner": "Mert Kaya",
  "baslangic": "2027-01-04T10:00:00", "bitis": "2027-01-04T10:30:00",
  "sureDakika": 30, "ucret": 750.0, "durum": "Bekliyor", "redNedeni": null, "muayeneNotu": null
}
```

Aynı hekime 10:15 için 60 dakikalık randevu istendiğinde:

```http
HTTP/1.1 409 Conflict

{
  "title": "Conflict", "status": 409,
  "detail": "Mert Kaya için 10:00-10:30 arası dolu. Bu hizmet 60 dakika sürdüğünden 10:15 uygun değil."
}
```

## MCP sunucusu

Adres: `http://localhost:5182/mcp` (Streamable HTTP)

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele()` | Okuma | Hizmetler, süre ve ücretleri |
| `hayvanlarim()` | Okuma | Kullanıcının hayvanları |
| `uygun_saatler(hizmetId, tarih)` | Okuma | O gün boş olan hekimler ve saatleri |
| `asi_takvimi(hayvanAdi)` | Okuma | Geçmiş, yaklaşan ve geciken aşılar |
| `randevularim()` | Okuma | Kullanıcının randevuları |
| `randevu_olustur(hayvanId, hizmetId, veterinerId, tarih, saat, not)` | **Yazma** | "Bekliyor" durumunda randevu açar, saat uygun değilse nedenini açıklar |

**Yetki:** Kullanıcı sitede "Yapay zekâ erişimi" sayfasından 90 gün geçerli kişisel bir anahtar oluşturur. Anahtar bir kez gösterilir, veritabanında yalnızca SHA-256 özeti saklanır. Anahtarsız istek 401 alır. Araçlar kullanıcıyı parametreden değil anahtardan tanır, bu yüzden yalnızca onun verisini döndürür.

**VS Code ile bağlanma** (`.vscode/mcp.json`; gerçek anahtarı depoya koymayın):

```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5182/mcp",
      "headers": { "Authorization": "Bearer vk_..." }
    }
  }
}
```

**Örnek çağrı:** `asi_takvimi(hayvanAdi: "Pamuk")`

```json
[{
  "hayvanId": 1, "hayvanAdi": "Pamuk",
  "gecmis": [
    { "asiAdi": "Kuduz", "yapildigiTarih": "2026-07-18", "sonrakiDozTarihi": "2027-07-18" },
    { "asiAdi": "Karma aşı", "yapildigiTarih": "2026-01-05", "sonrakiDozTarihi": "2027-01-05" },
    { "asiAdi": "Karma aşı", "yapildigiTarih": "2025-01-04", "sonrakiDozTarihi": "2026-01-04" }
  ],
  "yaklasan": [
    { "asiAdi": "Karma aşı", "yapildigiTarih": "2026-01-05", "sonrakiDozTarihi": "2027-01-05" },
    { "asiAdi": "Kuduz", "yapildigiTarih": "2026-07-18", "sonrakiDozTarihi": "2027-07-18" }
  ],
  "geciken": []
}]
```

**MCP istemcisinden ekran görüntüsü**

Görüntüler MCP Inspector'dan, Elif Demir'in anahtarıyla bağlanılarak alınmıştır.

`asi_takvimi`: Pamuk'un geçmiş ve yaklaşan aşıları

![MCP Inspector'da asi_takvimi çağrısı](docs/ekran/11-mcp-istemci.png)

`randevu_olustur`: "Bekliyor" durumunda yeni randevu

![MCP Inspector'da randevu_olustur çağrısı](docs/ekran/12-mcp-randevu.png)

## Ekran görüntüleri

| | |
|---|---|
| **Ana sayfa** ![Ana sayfa](docs/ekran/01-ana-sayfa.png) | **Üye kaydı, istemci tarafı doğrulama** ![Kayıt](docs/ekran/02-kayit-dogrulama.png) |
| **Hayvan ve aşı takvimi** ![Aşı takvimi](docs/ekran/03-hayvan-asi-takvimi.png) | **Randevu alma** ![Randevu alma](docs/ekran/04-randevu-al.png) |
| **Üyenin randevuları** ![Randevular](docs/ekran/05-randevularim.png) | **Hekim onayı** ![Onay](docs/ekran/06-hekim-onay.png) |
| **Hekim müsaitliği** ![Müsaitlik](docs/ekran/07-hekim-musaitlik.png) | **Admin özeti** ![Admin](docs/ekran/08-admin-panel.png) |
| **Hekim düzenleme** ![Hekim](docs/ekran/09-admin-hekim.png) | **Ciro raporu** ![Rapor](docs/ekran/10-admin-rapor.png) |
