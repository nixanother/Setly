namespace PTApp.Models;

// ---- Veritabanı tablosu DEĞİL: sadece sayfalara veri taşımak için (ViewModel) ----

// Akışta görünen kişi (koç ya da müşteri fark etmeksizin)
public class SosyalKisi
{
    public int KullaniciId { get; set; }
    public string Ad { get; set; } = "";
    public string? Foto { get; set; }
    public string Rol { get; set; } = "Musteri";   // "Koc" veya "Musteri"
    public string AltBaslik { get; set; } = "";    // koç için unvanı, müşteri için "Sporcu"
    public string Biyografi { get; set; } = "";
    public int? KocId { get; set; }
    public int? MusteriId { get; set; }

    public bool KocMu => Rol == "Koc";

    public string BasHarf => string.Concat(Ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => p[0]));

    // Fotoğrafı olmayanlara isimden sabit bir renk
    public string Renk
    {
        get
        {
            string[] renkler = { "#4f46e5", "#8b5cf6", "#ec4899", "#06b6d4", "#0f172a", "#10b981", "#f97316" };
            return renkler[Math.Abs(KullaniciId) % renkler.Length];
        }
    }
}

public class YorumKart
{
    public Yorum Yorum { get; set; } = null!;
    public SosyalKisi Yazar { get; set; } = null!;
}

public class GonderiKart
{
    public Gonderi Gonderi { get; set; } = null!;
    public SosyalKisi Yazar { get; set; } = null!;
    public int BegeniSayisi { get; set; }
    public bool BenBegendim { get; set; }
    public List<YorumKart> Yorumlar { get; set; } = new();
    public int YorumSayisi { get; set; } // ana sayfadaki özet kartlar için
}

public class ProfilSayfasi
{
    public SosyalKisi Kisi { get; set; } = null!;
    public int TakipciSayisi { get; set; }
    public int TakipSayisi { get; set; }
    public int GonderiSayisi { get; set; }
    public int AlinanBegeni { get; set; }
    public bool BenTakipEdiyorum { get; set; }
    public bool KendiProfilim { get; set; }
    public bool IlerlemeLinkiGoster { get; set; }
    public List<GonderiKart> Gonderiler { get; set; } = new();
}

// Ana sayfa için özet bilgiler
public class AnasayfaModel
{
    public int KocSayisi { get; set; }
    public int SporcuSayisi { get; set; }
    public int GonderiSayisi { get; set; }
    public int BegeniSayisi { get; set; }
    public List<Koc> Koclar { get; set; } = new();
    public List<GonderiKart> SonGonderiler { get; set; } = new();
}

// Giriş yapmış kullanıcının kişisel ana sayfası (pano)
public class PanoModel
{
    public SosyalKisi Ben { get; set; } = null!;
    public string Selam { get; set; } = "";
    public string Tarih { get; set; } = "";
    public int Takipci { get; set; }
    public int Takip { get; set; }
    public int GonderiSayim { get; set; }
    public List<GonderiKart> Akistan { get; set; } = new();
    public List<SosyalKisi> Onerilenler { get; set; } = new();

    // Sporcu (müşteri) için
    public Musteri? Musteri { get; set; }
    public Koc? Kocum { get; set; }
    public KoclukTalebi? BekleyenTalep { get; set; }
    public string ProgramBaslik { get; set; } = "";
    public List<AtananProgram> BugununProgrami { get; set; } = new();
    public int ToplamHareket { get; set; }
    public List<Ilerleme> SonKilolar { get; set; } = new(); // eskiden yeniye
    public int Seri { get; set; }                                  // kaç gün üst üste antrenman
    public int BuHaftaGun { get; set; }                            // bu hafta kaç gün antrenman
    public List<(string Kisa, DateTime Gun, bool Yapildi, bool Bugun)> Hafta { get; set; } = new();
    public AntrenmanKaydi? BugunkuKayit { get; set; }
    public List<AntrenmanKaydi> SonAntrenmanlar { get; set; } = new();

    // Koç için
    public Koc? Koc { get; set; }
    public List<KoclukTalebi> GelenTalepler { get; set; } = new();
    public List<SporcuOzet> Sporcularim { get; set; } = new();
}

public class SporcuOzet
{
    public Musteri Musteri { get; set; } = null!;
    public Ilerleme? SonKayit { get; set; }
    public double? Degisim { get; set; } // ilk kayıttan bu yana kilo farkı
    public int HareketSayisi { get; set; }
    public int Seri { get; set; }
    public int BuHaftaGun { get; set; }
}
