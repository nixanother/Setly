using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using PTApp.Data;
var builder = WebApplication.CreateBuilder(args);
// Veritabanı seçimi:
// - appsettings.Production.json içinde "SqlServer" bağlantısı varsa (canlı sunucu) SQL Server kullanılır
// - yoksa (kendi bilgisayarında) eskisi gibi SQLite dosyası (ptapp.db) kullanılır
var sqlServerBaglanti = builder.Configuration.GetConnectionString("SqlServer");
var sqlServerKullan = !string.IsNullOrWhiteSpace(sqlServerBaglanti);

builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (sqlServerKullan)
        o.UseSqlServer(sqlServerBaglanti, s => s.UseCompatibilityLevel(120)); // eski SQL Server sürümleriyle de uyumlu sorgular
    else
        o.UseSqlite("Data Source=ptapp.db");
});

// Add services to the container.
builder.Services.AddControllersWithViews();

// Çerez (cookie) tabanlı giriş sistemi
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesap/Giris";          // giriş gerekiyorsa buraya yönlendir
        o.AccessDeniedPath = "/Hesap/ErisimYok"; // yetki yoksa buraya yönlendir
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.Cookie.Name = "Setly.Oturum.v2"; // isim değişti: eski tüm oturumlar (çalınmış olanlar dahil) geçersiz
    });

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    // Yerel SQLite: veritabanı ASLA silinmez. Yeni tablo/sütun varsa sadece onlar eklenir,
    // kullanıcıların eklediği kayıtlar korunur. (Canlı SQL Server için aşağıdaki komutlar aynı işi yapar.)
    if (!sqlServerKullan)
    {
        SemaGuncelleyici.SqliteGuncelle(db);
    }

    // Canlı SQL Server: 11. haftada eklenen KoclukTalepleri tablosu yoksa oluştur (diğer veriler korunur)
    if (sqlServerKullan)
    {
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[KoclukTalepleri]') IS NULL
CREATE TABLE [KoclukTalepleri] (
    [TalepId] int NOT NULL IDENTITY,
    [MusteriId] int NOT NULL,
    [KocId] int NOT NULL,
    [Mesaj] nvarchar(max) NOT NULL,
    [Durum] nvarchar(max) NOT NULL,
    [Tarih] datetime2 NOT NULL,
    [YanitTarihi] datetime2 NULL,
    CONSTRAINT [PK_KoclukTalepleri] PRIMARY KEY ([TalepId]),
    CONSTRAINT [FK_KoclukTalepleri_Koclar_KocId] FOREIGN KEY ([KocId]) REFERENCES [Koclar] ([KocId]) ON DELETE CASCADE,
    CONSTRAINT [FK_KoclukTalepleri_Musteriler_MusteriId] FOREIGN KEY ([MusteriId]) REFERENCES [Musteriler] ([MusteriId]) ON DELETE CASCADE
);");
    }

    // Canlı SQL Server: 12. haftada eklenen sosyal tablolar ve müşteri profil sütunları (diğer veriler korunur)
    if (sqlServerKullan)
    {
        db.Database.ExecuteSqlRaw("IF COL_LENGTH('Musteriler','ProfilFoto') IS NULL ALTER TABLE [Musteriler] ADD [ProfilFoto] nvarchar(max) NULL;");
        db.Database.ExecuteSqlRaw("IF COL_LENGTH('Musteriler','Biyografi') IS NULL ALTER TABLE [Musteriler] ADD [Biyografi] nvarchar(max) NOT NULL CONSTRAINT [DF_Musteriler_Biyografi] DEFAULT N'';");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Gonderiler]') IS NULL
CREATE TABLE [Gonderiler] (
    [GonderiId] int NOT NULL IDENTITY,
    [KullaniciId] int NOT NULL,
    [Metin] nvarchar(max) NOT NULL,
    [GorselYolu] nvarchar(max) NULL,
    [Etiket] nvarchar(max) NOT NULL,
    [Tarih] datetime2 NOT NULL,
    CONSTRAINT [PK_Gonderiler] PRIMARY KEY ([GonderiId]),
    CONSTRAINT [FK_Gonderiler_Kullanicilar_KullaniciId] FOREIGN KEY ([KullaniciId]) REFERENCES [Kullanicilar] ([KullaniciId]) ON DELETE CASCADE
);");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Begeniler]') IS NULL
BEGIN
    CREATE TABLE [Begeniler] (
        [BegeniId] int NOT NULL IDENTITY,
        [GonderiId] int NOT NULL,
        [KullaniciId] int NOT NULL,
        [Tarih] datetime2 NOT NULL,
        CONSTRAINT [PK_Begeniler] PRIMARY KEY ([BegeniId]),
        CONSTRAINT [FK_Begeniler_Gonderiler_GonderiId] FOREIGN KEY ([GonderiId]) REFERENCES [Gonderiler] ([GonderiId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Begeniler_Kullanicilar_KullaniciId] FOREIGN KEY ([KullaniciId]) REFERENCES [Kullanicilar] ([KullaniciId])
    );
    CREATE UNIQUE INDEX [IX_Begeniler_GonderiId_KullaniciId] ON [Begeniler] ([GonderiId], [KullaniciId]);
END");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Yorumlar]') IS NULL
CREATE TABLE [Yorumlar] (
    [YorumId] int NOT NULL IDENTITY,
    [GonderiId] int NOT NULL,
    [KullaniciId] int NOT NULL,
    [Metin] nvarchar(max) NOT NULL,
    [Tarih] datetime2 NOT NULL,
    CONSTRAINT [PK_Yorumlar] PRIMARY KEY ([YorumId]),
    CONSTRAINT [FK_Yorumlar_Gonderiler_GonderiId] FOREIGN KEY ([GonderiId]) REFERENCES [Gonderiler] ([GonderiId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Yorumlar_Kullanicilar_KullaniciId] FOREIGN KEY ([KullaniciId]) REFERENCES [Kullanicilar] ([KullaniciId])
);");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Takipler]') IS NULL
BEGIN
    CREATE TABLE [Takipler] (
        [TakipId] int NOT NULL IDENTITY,
        [TakipEdenId] int NOT NULL,
        [TakipEdilenId] int NOT NULL,
        [Tarih] datetime2 NOT NULL,
        CONSTRAINT [PK_Takipler] PRIMARY KEY ([TakipId]),
        CONSTRAINT [FK_Takipler_Kullanicilar_TakipEdenId] FOREIGN KEY ([TakipEdenId]) REFERENCES [Kullanicilar] ([KullaniciId]),
        CONSTRAINT [FK_Takipler_Kullanicilar_TakipEdilenId] FOREIGN KEY ([TakipEdilenId]) REFERENCES [Kullanicilar] ([KullaniciId])
    );
    CREATE UNIQUE INDEX [IX_Takipler_TakipEdenId_TakipEdilenId] ON [Takipler] ([TakipEdenId], [TakipEdilenId]);
END");
    }

    // Canlı SQL Server: 13. haftada eklenen antrenman kaydı ve bildirim tabloları
    if (sqlServerKullan)
    {
        db.Database.ExecuteSqlRaw("IF COL_LENGTH('Gonderiler','DuzenlenmeTarihi') IS NULL ALTER TABLE [Gonderiler] ADD [DuzenlenmeTarihi] datetime2 NULL;");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[AntrenmanKayitlari]') IS NULL
CREATE TABLE [AntrenmanKayitlari] (
    [AntrenmanKaydiId] int NOT NULL IDENTITY,
    [MusteriId] int NOT NULL,
    [Tarih] datetime2 NOT NULL,
    [Baslik] nvarchar(max) NOT NULL,
    [Hareketler] nvarchar(max) NOT NULL,
    [TamamlananHareket] int NOT NULL,
    [ToplamHareket] int NOT NULL,
    [SureDakika] int NULL,
    [Not] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_AntrenmanKayitlari] PRIMARY KEY ([AntrenmanKaydiId]),
    CONSTRAINT [FK_AntrenmanKayitlari_Musteriler_MusteriId] FOREIGN KEY ([MusteriId]) REFERENCES [Musteriler] ([MusteriId]) ON DELETE CASCADE
);");
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Bildirimler]') IS NULL
BEGIN
    CREATE TABLE [Bildirimler] (
        [BildirimId] int NOT NULL IDENTITY,
        [AliciId] int NOT NULL,
        [GonderenId] int NULL,
        [Tur] nvarchar(max) NOT NULL,
        [Metin] nvarchar(max) NOT NULL,
        [Ozet] nvarchar(max) NULL,
        [Link] nvarchar(450) NULL,
        [Tarih] datetime2 NOT NULL,
        [Okundu] bit NOT NULL,
        CONSTRAINT [PK_Bildirimler] PRIMARY KEY ([BildirimId]),
        CONSTRAINT [FK_Bildirimler_Kullanicilar_AliciId] FOREIGN KEY ([AliciId]) REFERENCES [Kullanicilar] ([KullaniciId]),
        CONSTRAINT [FK_Bildirimler_Kullanicilar_GonderenId] FOREIGN KEY ([GonderenId]) REFERENCES [Kullanicilar] ([KullaniciId])
    );
    CREATE INDEX [IX_Bildirimler_AliciId_Okundu] ON [Bildirimler] ([AliciId], [Okundu]);
END");
    }

    // Canlı SQL Server: iletişim formu mesajları
    if (sqlServerKullan)
    {
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[IletisimMesajlari]') IS NULL
CREATE TABLE [IletisimMesajlari] (
    [IletisimMesajiId] int NOT NULL IDENTITY,
    [AdSoyad] nvarchar(max) NOT NULL,
    [Eposta] nvarchar(max) NOT NULL,
    [Konu] nvarchar(max) NOT NULL,
    [Mesaj] nvarchar(max) NOT NULL,
    [Tarih] datetime2 NOT NULL,
    [KullaniciId] int NULL,
    CONSTRAINT [PK_IletisimMesajlari] PRIMARY KEY ([IletisimMesajiId])
);");
    }

    // Canlı SQL Server: koç – sporcu mesajları
    if (sqlServerKullan)
    {
        db.Database.ExecuteSqlRaw(@"
IF OBJECT_ID(N'[Mesajlar]') IS NULL
BEGIN
    CREATE TABLE [Mesajlar] (
        [MesajId] int NOT NULL IDENTITY,
        [GonderenId] int NOT NULL,
        [AliciId] int NOT NULL,
        [Metin] nvarchar(max) NOT NULL,
        [Tarih] datetime2 NOT NULL,
        [Okundu] bit NOT NULL,
        CONSTRAINT [PK_Mesajlar] PRIMARY KEY ([MesajId])
    );
    CREATE INDEX [IX_Mesajlar_AliciId_Okundu] ON [Mesajlar] ([AliciId], [Okundu]);
    CREATE INDEX [IX_Mesajlar_GonderenId_AliciId] ON [Mesajlar] ([GonderenId], [AliciId]);
END");
    }

    GuvenlikGuncelleme.Uygula(db); // eski @ptapp.com hesaplarını yeni e-posta/şifreye taşır (bir kez)
    HesapSilici.AdaGoreSil(db, "mustafa", "lenk"); // proje sahibinin isteğiyle silinen hesap (yoksa bir şey yapmaz)
    SeedData.Ekle(db); // boşsa örnek verileri ekle
    YoneticiHesabi.Olustur(db); // hiç yönetici yoksa admin hesabı (yonetici@setly.app)
    SeedData.GercekMusterileriEkle(db); // Bahattin ve Yunus Emre (yoksa ekle)
    SeedData.AhmetGorselleriniEkle(db); // Ahmet'in fotoğrafı ve Preacher Curl (yoksa ekle)
    SeedData.TalepOrnekleriniEkle(db); // örnek bekleyen koçluk talebi (tablo boşsa)
    SeedData.SosyalOrnekleriEkle(db); // akış boşsa örnek gönderi, beğeni, yorum ve takipler
    SeedData.AntrenmanOrnekleriniEkle(db); // örnek antrenman geçmişi ve bildirimler (boşsa)
    SeedData.MesajOrnekleriniEkle(db); // örnek koç – sporcu sohbeti (boşsa)
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // yüklenen fotoğraflar (wwwroot/uploads) için
app.UseRouting();

app.UseAuthentication(); // önce kim olduğunu bul
app.UseAuthorization();  // sonra yetkisini kontrol et

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
