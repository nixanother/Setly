using Microsoft.EntityFrameworkCore;
using PTApp.Models;

namespace PTApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Koc> Koclar => Set<Koc>();
    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Models.AtananProgram> Programlar => Set<Models.AtananProgram>();
    public DbSet<Ilerleme> Ilerlemeler => Set<Ilerleme>();
    public DbSet<Rutin> Rutinler => Set<Rutin>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<KoclukTalebi> KoclukTalepleri => Set<KoclukTalebi>();

    // Sosyal kısım
    public DbSet<Gonderi> Gonderiler => Set<Gonderi>();
    public DbSet<Begeni> Begeniler => Set<Begeni>();
    public DbSet<Yorum> Yorumlar => Set<Yorum>();
    public DbSet<Takip> Takipler => Set<Takip>();

    // Antrenman kaydı ve bildirimler
    public DbSet<AntrenmanKaydi> AntrenmanKayitlari => Set<AntrenmanKaydi>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();

    // İletişim formu
    public DbSet<IletisimMesaji> IletisimMesajlari => Set<IletisimMesaji>();

    // Koç – sporcu mesajlaşma
    public DbSet<Mesaj> Mesajlar => Set<Mesaj>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aynı e-postayla iki hesap açılamaz
        modelBuilder.Entity<Kullanici>()
            .HasIndex(k => k.Eposta)
            .IsUnique();

        // Bir gönderi aynı kişi tarafından bir kez beğenilebilir
        modelBuilder.Entity<Begeni>()
            .HasIndex(b => new { b.GonderiId, b.KullaniciId })
            .IsUnique();

        // Aynı kişi birini iki kez takip edemez
        modelBuilder.Entity<Takip>()
            .HasIndex(t => new { t.TakipEdenId, t.TakipEdilenId })
            .IsUnique();

        // SQL Server aynı tabloya iki "cascade" yolunu kabul etmez; kullanıcı tarafındaki silmeyi kapatıyoruz.
        // (Gönderi silinince beğeni ve yorumları yine otomatik silinir.)
        modelBuilder.Entity<Begeni>()
            .HasOne(b => b.Kullanici).WithMany().HasForeignKey(b => b.KullaniciId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Yorum>()
            .HasOne(y => y.Kullanici).WithMany().HasForeignKey(y => y.KullaniciId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Takip>()
            .HasOne(t => t.TakipEden).WithMany().HasForeignKey(t => t.TakipEdenId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Takip>()
            .HasOne(t => t.TakipEdilen).WithMany().HasForeignKey(t => t.TakipEdilenId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Bildirim>()
            .HasOne(b => b.Alici).WithMany().HasForeignKey(b => b.AliciId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Bildirim>()
            .HasOne(b => b.Gonderen).WithMany().HasForeignKey(b => b.GonderenId)
            .OnDelete(DeleteBehavior.NoAction);
        modelBuilder.Entity<Bildirim>()
            .HasIndex(b => new { b.AliciId, b.Okundu });
        modelBuilder.Entity<Mesaj>()
            .HasIndex(m => new { m.AliciId, m.Okundu });
        modelBuilder.Entity<Mesaj>()
            .HasIndex(m => new { m.GonderenId, m.AliciId });
    }
}
