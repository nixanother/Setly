namespace PTApp.Models;

// Twitter gibi tek yönlü takip: TakipEden, TakipEdilen'i takip eder.
public class Takip
{
    public int TakipId { get; set; }

    public int TakipEdenId { get; set; }
    public Kullanici? TakipEden { get; set; }

    public int TakipEdilenId { get; set; }
    public Kullanici? TakipEdilen { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;
}
