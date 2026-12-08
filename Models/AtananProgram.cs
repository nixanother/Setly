using System.ComponentModel.DataAnnotations;

namespace PTApp.Models;

public class AtananProgram
{
    [Key]
    public int ProgramId { get; set; }
    public int KocId { get; set; }
    public int MusteriId { get; set; }
    public string HareketAdi { get; set; } = "";
    public string SetTekrar { get; set; } = "";
}