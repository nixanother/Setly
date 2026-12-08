using System.ComponentModel.DataAnnotations;

namespace PTApp.Models;

// Müşterinin bir koça gönderdiği koçluk başvurusu.
// Durum: "Beklemede" -> koç "Kabul" ya da "Red" eder.
public class KoclukTalebi
{
    [Key]
    public int TalepId { get; set; }

    public int MusteriId { get; set; }
    public Musteri? Musteri { get; set; }

    public int KocId { get; set; }
    public Koc? Koc { get; set; }

    public string Mesaj { get; set; } = "";          // müşterinin hedefi / notu
    public string Durum { get; set; } = "Beklemede"; // Beklemede, Kabul, Red
    public DateTime Tarih { get; set; } = DateTime.Now;
    public DateTime? YanitTarihi { get; set; }
}
