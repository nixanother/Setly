using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using PTApp.Models;

namespace PTApp.Data;

// Veritabanı boşsa örnek koç, rutin, müşteri, program ve ilerleme kayıtları ekler.
public static class SeedData
{
    public static void Ekle(AppDbContext db)
    {
        if (db.Koclar.Any()) return; // daha önce eklendiyse tekrar ekleme

        var ahmet = new Koc
        {
            AdSoyad = "Ahmet Yılmaz",
            Unvan = "Kuvvet ve Kondisyon Antrenörü",
            Uzmanlik = "Kas Gelişimi",
            Tanitim = "8 yıllık deneyimle hipertrofi ve kuvvet odaklı programlar hazırlıyorum. Yeni başlayanlardan ileri seviyeye kadar herkesle çalışıyorum.",
            Rutinler =
            {
                new Rutin { Baslik = "Push / Pull / Legs", Aciklama = "Haftada 6 gün, itme-çekme-bacak olarak bölünmüş kas gelişimi programı." },
                new Rutin { Baslik = "Başlangıç Full Body", Aciklama = "Haftada 3 gün, tüm vücudu çalıştıran temel hareketlerle giriş programı." },
                new Rutin { Baslik = "5x5 Kuvvet", Aciklama = "Squat, bench press ve deadlift ile temel kuvvet artışı." }
            }
        };

        var elif = new Koc
        {
            AdSoyad = "Elif Demir",
            Unvan = "Fitness Eğitmeni",
            Uzmanlik = "Yağ Yakımı",
            Tanitim = "Kardiyo ve direnç antrenmanını birleştirerek sağlıklı kilo vermeye odaklanıyorum. Beslenme takibiyle birlikte çalışırım.",
            Rutinler =
            {
                new Rutin { Baslik = "HIIT 30 Dakika", Aciklama = "Kısa ve yoğun interval antrenmanı, haftada 3-4 gün." },
                new Rutin { Baslik = "Kardiyo + Core", Aciklama = "Koşu bandı ve karın bölgesi çalışmalarından oluşan program." }
            }
        };

        var mert = new Koc
        {
            AdSoyad = "Mert Kaya",
            Unvan = "Fonksiyonel Antrenman Koçu",
            Uzmanlik = "Mobilite ve Esneklik",
            Tanitim = "Duruş bozuklukları ve hareket kısıtlılığı olanlar için fonksiyonel ve mobilite odaklı programlar hazırlıyorum.",
            Rutinler =
            {
                new Rutin { Baslik = "Sabah Mobilite", Aciklama = "Her gün 15 dakikalık eklem açıcı hareketler." },
                new Rutin { Baslik = "Fonksiyonel Güç", Aciklama = "Kettlebell ve vücut ağırlığıyla günlük hayata yönelik güç çalışması." }
            }
        };

        db.Koclar.AddRange(ahmet, elif, mert);
        db.SaveChanges(); // KocId değerleri burada oluşur

        var musteriler = new List<Musteri>
        {
            new Musteri
            {
                AdSoyad = "Can Öztürk", SecilenKocId = ahmet.KocId,
                Programlar =
                {
                    new AtananProgram { KocId = ahmet.KocId, HareketAdi = "Bench Press", SetTekrar = "4x8" },
                    new AtananProgram { KocId = ahmet.KocId, HareketAdi = "Squat", SetTekrar = "4x10" },
                    new AtananProgram { KocId = ahmet.KocId, HareketAdi = "Barbell Row", SetTekrar = "3x10" }
                },
                Ilerlemeler =
                {
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-28), Kilo = 72.0, Notlar = "Programa başladı" },
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-14), Kilo = 73.1, Notlar = "Bench press 60 kg'a çıktı" },
                    new Ilerleme { Tarih = DateTime.Today, Kilo = 74.0, Notlar = "Düzenli devam ediyor" }
                }
            },
            new Musteri
            {
                AdSoyad = "Zeynep Arslan", SecilenKocId = elif.KocId,
                Programlar =
                {
                    new AtananProgram { KocId = elif.KocId, HareketAdi = "Burpee", SetTekrar = "4x15" },
                    new AtananProgram { KocId = elif.KocId, HareketAdi = "Mountain Climber", SetTekrar = "3x30 sn" },
                    new AtananProgram { KocId = elif.KocId, HareketAdi = "Plank", SetTekrar = "3x45 sn" }
                },
                Ilerlemeler =
                {
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-30), Kilo = 68.5, Notlar = "Başlangıç ölçümü" },
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-15), Kilo = 66.8, Notlar = "Kardiyo süresi arttı" },
                    new Ilerleme { Tarih = DateTime.Today, Kilo = 65.4, Notlar = "Hedefe 3 kg kaldı" }
                }
            },
            new Musteri
            {
                AdSoyad = "Burak Şahin", SecilenKocId = ahmet.KocId, IlerlemeGizli = true,
                Programlar =
                {
                    new AtananProgram { KocId = ahmet.KocId, HareketAdi = "Deadlift", SetTekrar = "5x5" },
                    new AtananProgram { KocId = ahmet.KocId, HareketAdi = "Overhead Press", SetTekrar = "5x5" }
                },
                Ilerlemeler =
                {
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-20), Kilo = 85.0, Notlar = "Başlangıç ölçümü" },
                    new Ilerleme { Tarih = DateTime.Today, Kilo = 84.2, Notlar = "Deadlift 120 kg" }
                }
            },
            new Musteri
            {
                AdSoyad = "Ayşe Koç", SecilenKocId = mert.KocId,
                Programlar =
                {
                    new AtananProgram { KocId = mert.KocId, HareketAdi = "Kettlebell Swing", SetTekrar = "3x15" },
                    new AtananProgram { KocId = mert.KocId, HareketAdi = "Hip Opener", SetTekrar = "2x10" }
                },
                Ilerlemeler =
                {
                    new Ilerleme { Tarih = DateTime.Today.AddDays(-10), Kilo = 60.0, Notlar = "Bel ağrısı azaldı" },
                    new Ilerleme { Tarih = DateTime.Today, Kilo = 59.6, Notlar = "Esneklik gelişiyor" }
                }
            }
        };

        db.Musteriler.AddRange(musteriler);
        db.SaveChanges();

        // Örnek hesaplar (şifre hash'leri GuvenlikGuncelleme.cs içinde, düz şifre kodda yok)
        var hesaplar = new List<Kullanici>
        {
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("ahmet"), Rol = "Koc", KocId = ahmet.KocId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("elif"), Rol = "Koc", KocId = elif.KocId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("mert"), Rol = "Koc", KocId = mert.KocId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("can"), Rol = "Musteri", MusteriId = musteriler[0].MusteriId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("zeynep"), Rol = "Musteri", MusteriId = musteriler[1].MusteriId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("burak"), Rol = "Musteri", MusteriId = musteriler[2].MusteriId },
            new Kullanici { Eposta = GuvenlikGuncelleme.Eposta("ayse"), Rol = "Musteri", MusteriId = musteriler[3].MusteriId }
        };
        foreach (var h in hesaplar)
            h.SifreHash = GuvenlikGuncelleme.Hesaplar.Values.First(v => v.Eposta == h.Eposta).Hash;

        db.Kullanicilar.AddRange(hesaplar);
        db.SaveChanges();
    }

    // Gerçek müşteriler: Bahattin Conkara ve Yunus Emre Ersoy.
    // Koçları Ahmet Yılmaz; rutinleri ona atanmış program olarak eklenir.
    // E-postayla kontrol edildiği için veritabanı silinmeden, sadece eksikse eklenir.
    public static void GercekMusterileriEkle(AppDbContext db)
    {
        var ahmetEposta = GuvenlikGuncelleme.Eposta("ahmet");
        var kocId = db.Kullanicilar.FirstOrDefault(k => k.Eposta == ahmetEposta)?.KocId;

        MusteriVeHesapEkle(db, GuvenlikGuncelleme.Eposta("bahattin"), "Bahattin Conkara", kocId, new (string, string)[]
        {
            // Pazartesi
            ("Pzt · Plate Loaded Chest Press", "2x5-6 (RIR 1)"),
            ("Pzt · Smith Machine Low Incline Press", "2x5-6 (RIR 1)"),
            ("Pzt · Chest Fly Machine", "1x6-8 (Failure)"),
            ("Pzt · Shoulder Press Machine", "2x6-8 (RIR 1)"),
            ("Pzt · Lateral Raise", "3x8-10 (Failure)"),
            ("Pzt · Triceps Pushdown", "2x6-8 (Failure)"),
            ("Pzt · Overhead Rope Extension", "2x8-10 (Failure)"),
            // Salı
            ("Salı · Lat Pulldown", "2x6-8 (RIR 1-Failure)"),
            ("Salı · Plate Loaded Wide Grip Row", "3x6-8 (RIR 1-Failure)"),
            ("Salı · Cable Row", "1x8-10 (Failure)"),
            ("Salı · Incline Dumbbell Curl", "2x6-8 (Failure)"),
            ("Salı · Cable Curl", "2x6-8 (Failure)"),
            ("Salı · Hammer Curl + Reverse Barbell Curl (süperset)", "2x8-10 (Failure)"),
            // Çarşamba
            ("Çrş · Leg Press", "2x6-8 (RIR 1-2)"),
            ("Çrş · Smith Machine Squat", "2x6-8 (RIR 1-2)"),
            ("Çrş · Leg Extension", "2x8-10 (Failure)"),
            ("Çrş · Seated Leg Curl", "3x8-10 (RIR 1)"),
            // Cuma
            ("Cuma · Shoulder Press Machine", "2x6-8 (RIR 1)"),
            ("Cuma · Lateral Raise", "3x8-10 (Failure)"),
            ("Cuma · Smith Machine Low Incline Press", "2x5-6 (RIR 1)"),
            ("Cuma · Chest Fly Machine", "2x6-8 (Failure)"),
            ("Cuma · Cable Rear Delt Fly", "2x8-10 (Failure)"),
            ("Cuma · Triceps Pushdown", "2x6-8 (Failure)"),
            ("Cuma · Overhead Rope Extension", "2x8-10 (Failure)"),
            // Cumartesi
            ("Cmt · Plate Loaded Wide Grip Row", "3x6-8 (RIR 1-Failure)"),
            ("Cmt · Lat Pulldown", "3x6-8 (RIR 1-Failure)"),
            ("Cmt · Romanian Deadlift", "2x5-6 (RIR 1-2)"),
            ("Cmt · Cable Curl", "2x6-8 (Failure)"),
            ("Cmt · Hammer Curl + Reverse Barbell Curl (süperset)", "2x8-10 (Failure)"),
            ("Cmt · Leg Extension", "2x6-8 (Failure)"),
            ("Cmt · Seated Leg Curl", "1x8-10 (Failure)"),
            // Her 2 antrenmanın sonunda
            ("Her 2 antrenmanda bir · Cable Crunch", "3x10"),
            ("Her 2 antrenmanda bir · Standing Calf Raise", "3x10")
        });

        MusteriVeHesapEkle(db, GuvenlikGuncelleme.Eposta("yunus"), "Yunus Emre Ersoy", kocId, new (string, string)[]
        {
            // Upper (Pazartesi – Perşembe)
            ("Upper · Incline Machine Press", "3 set"),
            ("Upper · Butterfly", "3 set"),
            ("Upper · Shoulder Press Machine", "3 set"),
            ("Upper · Lateral Raise (Dumbbell)", "3 set"),
            ("Upper · Lat Pulldown", "3 set"),
            ("Upper · Chest Supported Wide Grip Row", "3 set"),
            ("Upper · Incline Curl", "3 set"),
            ("Upper · Reverse Cable Curl", "2 set"),
            ("Upper · Rope Pushdown", "3 set"),
            // Lower (Salı – Cuma)
            ("Lower · Smith Machine Squat", "3 set"),
            ("Lower · Dumbbell Lunge", "3 set"),
            ("Lower · Leg Extension", "3 set"),
            ("Lower · Lying Leg Curl", "3 set"),
            ("Lower · Calf Raise", "3 set"),
            ("Lower · Cable Crunch", "2 set"),
            ("Lower · Leg Raise", "2 set")
        });
    }

    // Bu e-postayla müşteri hesabı yoksa müşteriyi, programını ve giriş hesabını (şifre hash'i GuvenlikGuncelleme.cs içinde) ekler
    private static void MusteriVeHesapEkle(AppDbContext db, string eposta, string adSoyad, int? kocId, (string Hareket, string SetTekrar)[] program)
    {
        var mevcut = db.Kullanicilar.FirstOrDefault(k => k.Eposta == eposta);
        if (mevcut != null && mevcut.Rol == "Musteri") return; // zaten eklenmiş

        // Önceki sürümde koç olarak eklendiyse o kaydı kaldır
        if (mevcut != null && mevcut.Rol == "Koc")
        {
            var eskiKoc = db.Koclar.Include(k => k.Rutinler).FirstOrDefault(k => k.KocId == mevcut.KocId);
            if (eskiKoc != null)
            {
                db.Rutinler.RemoveRange(eskiKoc.Rutinler);
                db.Koclar.Remove(eskiKoc);
            }
            db.Kullanicilar.Remove(mevcut);
            db.SaveChanges();
        }

        var musteri = new Musteri { AdSoyad = adSoyad, SecilenKocId = kocId };
        if (kocId != null)
        {
            foreach (var (hareket, setTekrar) in program)
                musteri.Programlar.Add(new AtananProgram { KocId = kocId.Value, HareketAdi = hareket, SetTekrar = setTekrar });
        }
        db.Musteriler.Add(musteri);
        db.SaveChanges();

        var hesap = new Kullanici { Eposta = eposta, Rol = "Musteri", MusteriId = musteri.MusteriId };
        hesap.SifreHash = GuvenlikGuncelleme.Hesaplar.Values.First(v => v.Eposta == eposta).Hash;
        db.Kullanicilar.Add(hesap);
        db.SaveChanges();
    }

    // Ahmet Yılmaz'ın profil fotoğrafı ve Preacher Curl rutini.
    // Görseller wwwroot/images içinde sabit duruyor; hem yerel hem canlı veritabanına eksikse eklenir.
    public static void AhmetGorselleriniEkle(AppDbContext db)
    {
        var ahmet = db.Koclar.Include(k => k.Rutinler).FirstOrDefault(k => k.AdSoyad == "Ahmet Yılmaz");
        if (ahmet == null) return;

        if (string.IsNullOrEmpty(ahmet.ProfilFoto))
            ahmet.ProfilFoto = "/images/koclar/ahmet-yilmaz.jpeg";

        if (!ahmet.Rutinler.Any(r => r.Baslik == "Preacher Curl"))
        {
            ahmet.Rutinler.Add(new Rutin
            {
                Baslik = "Preacher Curl",
                GorselYolu = "/images/rutinler/preacher-curl.webp",
                Aciklama = "Haftada 1 ila 2 gün biceps (veya kol/üst vücut) antrenmanlarına eklemek optimal gelişim için yeterlidir. " +
                           "Genellikle 3-4 set ve 8-12 tekrar aralığında uygulanır. Yeni başlayanlardan ileri seviye sporculara kadar herkes uygulayabilir."
            });
        }

        db.SaveChanges();
    }

    // Koç panelinde görünsün diye örnek bir bekleyen talep: Ayşe Koç -> Ahmet Yılmaz
    public static void TalepOrnekleriniEkle(AppDbContext db)
    {
        if (db.KoclukTalepleri.Any()) return;

        var ahmet = db.Koclar.FirstOrDefault(k => k.AdSoyad == "Ahmet Yılmaz");
        var ayse = db.Musteriler.FirstOrDefault(m => m.AdSoyad == "Ayşe Koç");
        if (ahmet == null || ayse == null) return;

        db.KoclukTalepleri.Add(new KoclukTalebi
        {
            KocId = ahmet.KocId,
            MusteriId = ayse.MusteriId,
            Mesaj = "Mobilite çalışmalarımdan sonra kas kütlesi de kazanmak istiyorum. Haftada 3 gün antrenman yapabilirim.",
            Durum = "Beklemede",
            Tarih = DateTime.Now.AddDays(-1)
        });
        db.SaveChanges();
    }

    // Akış boş görünmesin diye örnek gönderiler, beğeniler, yorumlar ve takipler (Gonderiler tablosu boşsa)
    public static void SosyalOrnekleriEkle(AppDbContext db)
    {
        if (db.Gonderiler.Any()) return;

        var hesaplar = db.Kullanicilar.ToList();
        int? Id(string ad) => hesaplar.FirstOrDefault(h => h.Eposta == GuvenlikGuncelleme.Eposta(ad))?.KullaniciId;

        var simdi = DateTime.Now;
        var ornekler = new (string Kim, string Etiket, string Metin, string? Gorsel, double SaatOnce)[]
        {
            ("ahmet", "Rutin", "Bu haftanın rutini: Preacher Curl 💪\n3-4 set, 8-12 tekrar. Dirsekleri pede sabitle, ağırlığı yavaş indir. Negatif kısım kası büyütür!", "/images/rutinler/preacher-curl.webp", 50),
            ("elif", "Motivasyon", "Sabah 7 HIIT grubumuz bugün 12 kişiydi 🔥 Burpee'lerden kaçış yok 😄 Yarın aynı saatte görüşüyoruz!", null, 30),
            ("bahattin", "İlerleme", "8 haftadır Ahmet hocayla çalışıyorum. Chest press'te 60 kg'dan 75 kg'a çıktım 🎉 Disiplin her şeydir.", null, 20),
            ("ahmet", "Rutin", "Hypertrophy Max programı yayında! Haftada 5 gün, kas grubu başına 10-20 set. Sorularınızı yorumlara yazın 👇", "/images/rutinler/hypertrophy-max.jpg", 12),
            ("yunus", "Antrenman", "Upper günü tamamlandı ✅ Incline machine press'te kişisel rekor kırdım. Sırada lower var 🦵", null, 6),
            ("mert", "Beslenme", "Hatırlatma: Toparlanmanın yarısı uyku ve beslenme. Antrenmandan sonra 1-2 saat içinde protein almayı ihmal etmeyin 🥚🍗", null, 3),
            ("ayse", "Antrenman", "Hip opener + kettlebell swing kombinasyonu bel ağrımı çok azalttı 🙏 Mobiliteyi küçümsemeyin!", null, 1),
        };

        var gonderiler = new List<Gonderi>();
        foreach (var o in ornekler)
        {
            var kim = Id(o.Kim);
            if (kim == null) continue;
            gonderiler.Add(new Gonderi
            {
                KullaniciId = kim.Value,
                Etiket = o.Etiket,
                Metin = o.Metin,
                GorselYolu = o.Gorsel,
                Tarih = simdi.AddHours(-o.SaatOnce)
            });
        }
        if (gonderiler.Count == 0) return;
        db.Gonderiler.AddRange(gonderiler);
        db.SaveChanges();

        Gonderi? G(string kim, string etiket) => gonderiler.FirstOrDefault(g => g.KullaniciId == Id(kim) && g.Etiket == etiket);

        // Beğeniler
        void Begen(Gonderi? g, params string[] kimler)
        {
            if (g == null) return;
            foreach (var k in kimler)
            {
                var id = Id(k);
                if (id != null && id != g.KullaniciId)
                    db.Begeniler.Add(new Begeni { GonderiId = g.GonderiId, KullaniciId = id.Value, Tarih = g.Tarih.AddMinutes(30) });
            }
        }
        var preacher = gonderiler.FirstOrDefault(g => g.GorselYolu == "/images/rutinler/preacher-curl.webp");
        var hypertrophy = gonderiler.FirstOrDefault(g => g.GorselYolu == "/images/rutinler/hypertrophy-max.jpg");
        Begen(preacher, "bahattin", "yunus", "can", "burak", "elif");
        Begen(hypertrophy, "bahattin", "yunus", "can", "zeynep");
        Begen(G("elif", "Motivasyon"), "zeynep", "ayse", "mert", "ahmet");
        Begen(G("bahattin", "İlerleme"), "ahmet", "yunus", "can", "elif", "burak", "ayse");
        Begen(G("yunus", "Antrenman"), "bahattin", "ahmet");
        Begen(G("mert", "Beslenme"), "ayse", "elif", "zeynep");
        Begen(G("ayse", "Antrenman"), "mert", "zeynep");

        // Yorumlar
        void Yorumla(Gonderi? g, string kim, string metin, int dk)
        {
            var id = Id(kim);
            if (g == null || id == null) return;
            db.Yorumlar.Add(new Yorum { GonderiId = g.GonderiId, KullaniciId = id.Value, Metin = metin, Tarih = g.Tarih.AddMinutes(dk) });
        }
        Yorumla(preacher, "bahattin", "Dün denedim, ertesi gün kollarımı kaldıramadım 😅", 40);
        Yorumla(preacher, "ahmet", "Normal Bahattin, 48 saat dinlendir 💪", 75);
        Yorumla(G("bahattin", "İlerleme"), "ahmet", "Gurur duyuyorum, böyle devam! 🔥", 25);
        Yorumla(G("bahattin", "İlerleme"), "yunus", "Helal olsun abi 👏", 50);
        Yorumla(hypertrophy, "can", "Yeni başlayan biri de yapabilir mi hocam?", 60);
        Yorumla(hypertrophy, "ahmet", "Önce 3 gün full body ile başla Can, 2 ay sonra geçeriz 👍", 90);
        Yorumla(G("ayse", "Antrenman"), "mert", "Harika gidiyorsun Ayşe 🙌", 20);

        // Takipler
        void TakipEt(string kim, params string[] kimleri)
        {
            var id = Id(kim);
            if (id == null) return;
            foreach (var k in kimleri)
            {
                var hedef = Id(k);
                if (hedef != null && hedef != id)
                    db.Takipler.Add(new Takip { TakipEdenId = id.Value, TakipEdilenId = hedef.Value, Tarih = simdi.AddDays(-3) });
            }
        }
        TakipEt("bahattin", "ahmet", "yunus", "elif");
        TakipEt("yunus", "ahmet", "bahattin");
        TakipEt("can", "ahmet", "mert");
        TakipEt("burak", "ahmet");
        TakipEt("zeynep", "elif", "ahmet");
        TakipEt("ayse", "mert", "elif");
        TakipEt("ahmet", "bahattin", "yunus");
        TakipEt("elif", "zeynep", "ahmet");
        TakipEt("mert", "ayse");

        db.SaveChanges();
    }

    // Örnek antrenman geçmişi (seri görünsün diye) ve mevcut beğeni/yorum/takiplerden bildirimler
    // Örnek koç – sporcu sohbeti (mesaj tablosu boşsa): Bahattin ve koçu arasında
    public static void MesajOrnekleriniEkle(AppDbContext db)
    {
        if (db.Mesajlar.Any()) return;
        var sporcu = db.Musteriler.FirstOrDefault(m => m.AdSoyad == "Bahattin Conkara" && m.SecilenKocId != null)
                     ?? db.Musteriler.FirstOrDefault(m => m.SecilenKocId != null);
        if (sporcu == null) return;
        var sporcuHesap = db.Kullanicilar.FirstOrDefault(k => k.MusteriId == sporcu.MusteriId);
        var kocHesap = db.Kullanicilar.FirstOrDefault(k => k.KocId == sporcu.SecilenKocId);
        if (sporcuHesap == null || kocHesap == null) return;

        var t = DateTime.Now.AddDays(-1).Date.AddHours(19);
        (bool kocYazdi, string metin, int dk)[] konusma =
        {
            (false, "Hocam merhaba, bugün squat'ta dizimde biraz zorlandım. Ağırlığı düşürsem mi?", 0),
            (true, "Merhaba! Ağrı mı var yoksa sadece zorlanma mı? Ağrı varsa bu hafta %20 düşürelim, formu oturtalım.", 12),
            (false, "Ağrı yok, sadece son setlerde formum bozuluyor.", 15),
            (true, "Tamam o zaman ağırlık aynı kalsın ama son seti 8 yerine 6 tekrar yap. Perşembe tekrar bakarız 💪", 21),
            (false, "Anlaştık, teşekkürler hocam!", 23),
        };
        foreach (var (kocYazdi, metin, dk) in konusma)
        {
            db.Mesajlar.Add(new Mesaj
            {
                GonderenId = kocYazdi ? kocHesap.KullaniciId : sporcuHesap.KullaniciId,
                AliciId = kocYazdi ? sporcuHesap.KullaniciId : kocHesap.KullaniciId,
                Metin = metin,
                Tarih = t.AddMinutes(dk),
                Okundu = true
            });
        }
        db.SaveChanges();
    }

    public static void AntrenmanOrnekleriniEkle(AppDbContext db)
    {
        var bugun = DateTime.Today;

        if (!db.AntrenmanKayitlari.Any())
        {
            var bahattin = db.Musteriler.FirstOrDefault(m => m.AdSoyad == "Bahattin Conkara");
            if (bahattin != null)
            {
                string[] basliklar = { "Perşembe antrenmanı", "Çarşamba antrenmanı", "Salı antrenmanı", "Pazartesi antrenmanı", "Cumartesi antrenmanı" };
                int[] gunOnce = { 1, 2, 3, 4, 6 };
                for (var i = 0; i < gunOnce.Length; i++)
                {
                    db.AntrenmanKayitlari.Add(new AntrenmanKaydi
                    {
                        MusteriId = bahattin.MusteriId,
                        Tarih = bugun.AddDays(-gunOnce[i]).AddHours(18),
                        Baslik = basliklar[i],
                        Hareketler = "Lat Pulldown · 2x6-8\nCable Row · 1x8-10\nIncline Dumbbell Curl · 2x6-8",
                        TamamlananHareket = i == 2 ? 5 : 6,
                        ToplamHareket = 6,
                        SureDakika = 55 + i * 5
                    });
                }
            }

            var yunus = db.Musteriler.FirstOrDefault(m => m.AdSoyad == "Yunus Emre Ersoy");
            if (yunus != null)
            {
                foreach (var (once, baslik) in new[] { (1, "Lower günü"), (3, "Upper günü"), (5, "Lower günü") })
                {
                    db.AntrenmanKayitlari.Add(new AntrenmanKaydi
                    {
                        MusteriId = yunus.MusteriId,
                        Tarih = bugun.AddDays(-once).AddHours(19),
                        Baslik = baslik,
                        Hareketler = baslik == "Upper günü" ? "Incline Machine Press · 3 set\nLat Pulldown · 3 set" : "Smith Machine Squat · 3 set\nLeg Extension · 3 set",
                        TamamlananHareket = 8,
                        ToplamHareket = 9,
                        SureDakika = 70
                    });
                }
            }
            db.SaveChanges();
        }

        if (!db.Bildirimler.Any())
        {
            var gonderiSahibi = db.Gonderiler.ToDictionary(g => g.GonderiId, g => g.KullaniciId);
            string Link(int gonderiId) => "/Sosyal/Profil/" + gonderiSahibi[gonderiId] + "#g" + gonderiId;

            foreach (var b in db.Begeniler.ToList())
                if (gonderiSahibi.ContainsKey(b.GonderiId) && gonderiSahibi[b.GonderiId] != b.KullaniciId)
                    db.Bildirimler.Add(new Bildirim { AliciId = gonderiSahibi[b.GonderiId], GonderenId = b.KullaniciId, Tur = "Begeni", Metin = "gönderini beğendi", Link = Link(b.GonderiId), Tarih = b.Tarih, Okundu = true });

            foreach (var y in db.Yorumlar.ToList())
                if (gonderiSahibi.ContainsKey(y.GonderiId) && gonderiSahibi[y.GonderiId] != y.KullaniciId)
                    db.Bildirimler.Add(new Bildirim { AliciId = gonderiSahibi[y.GonderiId], GonderenId = y.KullaniciId, Tur = "Yorum", Metin = "gönderine yorum yaptı", Ozet = y.Metin, Link = Link(y.GonderiId), Tarih = y.Tarih, Okundu = true });

            foreach (var t in db.Takipler.ToList())
                db.Bildirimler.Add(new Bildirim { AliciId = t.TakipEdilenId, GonderenId = t.TakipEdenId, Tur = "Takip", Metin = "seni takip etmeye başladı", Link = "/Sosyal/Profil/" + t.TakipEdenId, Tarih = t.Tarih, Okundu = true });

            db.SaveChanges();

            // Herkesin en yeni 3 bildirimi okunmamış görünsün
            foreach (var grup in db.Bildirimler.ToList().GroupBy(b => b.AliciId))
                foreach (var b in grup.OrderByDescending(b => b.Tarih).Take(3))
                    b.Okundu = false;
            db.SaveChanges();
        }
    }
}
