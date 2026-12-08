namespace PTApp.Models;

// Bir kullanıcının bir gönderiyi beğenmesi. Aynı gönderi iki kez beğenilemez (benzersiz index).
public class Begeni
{
    public int BegeniId { get; set; }

    public int GonderiId { get; set; }
    public Gonderi? Gonderi { get; set; }

    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;
}
