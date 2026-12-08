namespace PTApp.Models;

// Akışta paylaşılan gönderi (Twitter'daki tweet gibi). Koç da müşteri de paylaşabilir.
public class Gonderi
{
    public int GonderiId { get; set; }

    public int KullaniciId { get; set; }          // paylaşan hesap
    public Kullanici? Kullanici { get; set; }

    public string Metin { get; set; } = "";
    public string? GorselYolu { get; set; }        // isteğe bağlı fotoğraf
    public string Etiket { get; set; } = "Antrenman"; // Antrenman, Rutin, İlerleme, Beslenme, Motivasyon
    public DateTime Tarih { get; set; } = DateTime.Now;
    public DateTime? DuzenlenmeTarihi { get; set; }    // düzenlendiyse "düzenlendi" yazar

    public List<Begeni> Begeniler { get; set; } = new();
    public List<Yorum> Yorumlar { get; set; } = new();
}
