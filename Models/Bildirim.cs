namespace PTApp.Models;

// "Ahmet gönderini beğendi" gibi bildirimler
public class Bildirim
{
    public int BildirimId { get; set; }

    public int AliciId { get; set; }           // bildirimi alan hesap (KullaniciId)
    public Kullanici? Alici { get; set; }

    public int? GonderenId { get; set; }       // işlemi yapan hesap
    public Kullanici? Gonderen { get; set; }

    public string Tur { get; set; } = "";      // Begeni, Yorum, Takip, YeniTalep, TalepKabul, TalepRed, Antrenman
    public string Metin { get; set; } = "";    // "gönderini beğendi"
    public string? Ozet { get; set; }          // gönderiden kısa alıntı
    public string? Link { get; set; }          // tıklanınca gidilecek sayfa
    public DateTime Tarih { get; set; } = DateTime.Now;
    public bool Okundu { get; set; }
}
