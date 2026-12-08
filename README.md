# Setly 💪

**Koç · Sporcu · Topluluk tek uygulamada**

Setly (eski adı PT-App), kişisel antrenörleri (koç) ve sporcuları buluşturan; antrenman programını, gelişim takibini ve sosyal topluluğu tek bir yerde toplayan bir web uygulamasıdır. Akdeniz Üniversitesi Bilgisayar Programcılığı bölümü **Sistem Analizi** dersi dönem projesi olarak geliştirilmiştir.

🔗 **Canlı sürüm:** http://ptapp.runasp.net

![Setly ana sayfa](docs/anasayfa.jpg)

## Problem ve çözüm

Salona giden kişilerin koçlarından aldığı programlar kâğıtta ya da mesajlaşma uygulamalarında kayboluyor, gelişimlerini düzenli takip edemedikleri için de motivasyonları düşüyor. Setly koç ile sporcuyu tek bir platformda buluşturarak bu sorunu çözer.

## Özellikler

**Sporcu**
- Koçları uzmanlık alanına göre inceleme ve koçluk talebi gönderme
- Koçun atadığı programı işaretleyerek antrenman kaydı, günlük seri (streak)
- Kilo girişi ve gelişim grafiği, ilerlemeyi gizleme seçeneği

**Koç**
- Koçluk taleplerini kabul / red etme
- Sporculara hareket, set ve tekrar bilgisiyle program atama
- Profil düzenleme ve görselli rutin paylaşma

**Ortak**
- Kişisel pano (giriş yapınca kullanıcıya özel ana sayfa)
- Sosyal akış: fotoğraflı gönderi, beğeni, yorum, takip, etiketler
- Koç – sporcu birebir mesajlaşma (okundu bilgisiyle)
- Bildirimler ve arama
- Hesap ayarları: ad, e-posta, şifre değiştirme ve hesap silme
- Hakkımızda ve iletişim formu
- Mobil uyumlu arayüz (telefonda alt menü)

| Kişisel pano | Sosyal akış | Mesajlar |
|---|---|---|
| ![Pano](docs/pano.png) | ![Akış](docs/akis.png) | ![Mesajlar](docs/mesajlar.png) |

## Teknolojiler

- **ASP.NET Core MVC** (.NET 10, C#)
- **Entity Framework Core**: geliştirmede SQLite, canlıda SQL Server
- Çerez (cookie) tabanlı kimlik doğrulama, rol bazlı yetkilendirme (Koç / Sporcu)
- Şifreler PBKDF2 ile hash'lenerek saklanır
- Bootstrap + özel CSS ve JavaScript (animasyonlar, sayfa yenilenmeden beğeni ve mesajlaşma)
- Yayın: MonsterASP.NET

## Analiz ve tasarım

| ER diyagramı (15 tablo) | Use-case diyagramı |
|---|---|
| ![ER diyagramı](docs/er-diyagrami.png) | ![Use-case diyagramı](docs/use-case-diyagrami.png) |

Mesaj gönderme sıralama (sequence) diyagramı: [docs/mesaj-sirali-diyagram.png](docs/mesaj-sirali-diyagram.png)

## Proje yapısı

```
Controllers/   Sayfaların mantığı (Hesap, Koçlar, Müşteriler, Sosyal, Mesaj, Bildirim…)
Models/        Veritabanı tabloları ve sayfa modelleri
Views/         Razor sayfaları
Data/          AppDbContext, örnek veriler, şema güncelleme
Yardimci/      Ortak yardımcı sınıflar (oturum, zaman, bildirim, mesaj…)
wwwroot/       CSS, JavaScript ve görseller
```

## Çalıştırma

1. Projeyi Visual Studio ile açıp çalıştırın (ya da klasörde `dotnet run`).
2. `appsettings.Production.json` yoksa uygulama yerelde **SQLite** (`ptapp.db`) kullanır; veritabanı ve örnek veriler ilk açılışta otomatik oluşur.
3. SQL Server kullanmak için `appsettings.Production.example.json` dosyasını `appsettings.Production.json` adıyla kopyalayıp bağlantı bilgilerinizi girin.

---

Zeynep Hüma Esen · Akdeniz Üniversitesi, Bilgisayar Programcılığı · 2026
