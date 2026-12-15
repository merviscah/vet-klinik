using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Guvenlik;
using VetKlinik.Mcp;
using VetKlinik.Models.Varliklar;
using VetKlinik.Servisler;
using VetKlinik.Veri;

var builder = WebApplication.CreateBuilder(args);

// ---------- Veritabanı ----------
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
builder.Services.AddDbContext<VetContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan")));

// ---------- Kimlik ve yetki ----------
builder.Services.AddIdentity<Kullanici, IdentityRole>(o =>
    {
        // Ödevdeki Admin şifresi "sau" olduğu için Identity kuralı 3 karaktere indirildi.
        // Üye kaydında en az 6 karakter kuralını KayitForm uygular.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = o.Password.RequireLowercase = o.Password.RequireUppercase = o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<VetContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.AccessDeniedPath = "/Hesap/Yetkisiz";
});
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, ErisimAnahtariHandler>(ErisimAnahtariHandler.Sema, null);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Mcp", p => p.AddAuthenticationSchemes(ErisimAnahtariHandler.Sema).RequireAuthenticatedUser());

// ---------- Servis katmanı (MVC, REST ve MCP ortak kullanır) ----------
builder.Services.AddScoped<KlinikServisi>();
builder.Services.AddScoped<VeterinerServisi>();
builder.Services.AddScoped<HayvanServisi>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<RaporServisi>();
builder.Services.AddScoped<AnahtarServisi>();
builder.Services.AddSingleton<FotografDeposu>();

// ---------- MVC ve MCP ----------
builder.Services.AddControllersWithViews(o =>
    {
        var m = o.ModelBindingMessageProvider;
        m.SetValueMustNotBeNullAccessor(_ => "Bu alan gerekli.");
        m.SetAttemptedValueIsInvalidAccessor((deger, _) => $"\"{deger}\" geçerli bir değer değil.");
        m.SetValueMustBeANumberAccessor(_ => "Sayı girin.");
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddMcpServer().WithHttpTransport(o => o.Stateless = true).WithTools<KlinikAraclari>();

var app = builder.Build();

await IlkVeri.HazirlaAsync(app.Services);

var turkce = CultureInfo.GetCultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new(turkce), SupportedCultures = [turkce], SupportedUICultures = [turkce]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Hata");
    app.UseHsts();
    app.UseHttpsRedirection();
}
// 404 gibi boş cevaplarda sayfa gösterilir; REST ve MCP istemcileri HTML değil, kodu görmelidir.
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/api") && !c.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Hata", "?kod={0}"));

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute("areas", "{area:exists}/{controller=Panel}/{action=Index}/{id?}").WithStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.MapMcp("/mcp").RequireAuthorization("Mcp");

app.Run();
