using System.ComponentModel.DataAnnotations;

namespace PTApp.Models;

public class Ilerleme
{
    [Key]
    public int KayitId { get; set; }
    public int MusteriId { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
    public double Kilo { get; set; }
    public string Notlar { get; set; } = "";
}