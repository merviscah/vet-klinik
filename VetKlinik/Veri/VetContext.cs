using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models.Varliklar;

namespace VetKlinik.Veri;

public class VetContext(DbContextOptions<VetContext> options) : IdentityDbContext<Kullanici>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<ErisimAnahtari> ErisimAnahtarlari => Set<ErisimAnahtari>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        b.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        b.Entity<EvcilHayvan>().Property(h => h.Kilo).HasPrecision(6, 2);

        b.Entity<Uzmanlik>().HasIndex(u => u.Ad).IsUnique();
        b.Entity<Hizmet>().HasIndex(h => h.Ad).IsUnique();
        b.Entity<CalismaSaati>().HasIndex(c => new { c.KlinikId, c.Gun }).IsUnique();
        b.Entity<ErisimAnahtari>().HasIndex(a => a.AnahtarOzeti).IsUnique();
        b.Entity<Veteriner>().HasIndex(v => v.KullaniciId).IsUnique();
        b.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });

        // Randevusu olan hayvan, hizmet veya hekim silinemez: geçmiş kayıtlar kaybolmasın.
        b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany().OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular).OnDelete(DeleteBehavior.Restrict);
    }
}
