namespace PTApp.Models;

// Gönderiye yazılan yorum
public class Yorum
{
    public int YorumId { get; set; }

    public int GonderiId { get; set; }
    public Gonderi? Gonderi { get; set; }

    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public string Metin { get; set; } = "";
    public DateTime Tarih { get; set; } = DateTime.Now;
}
