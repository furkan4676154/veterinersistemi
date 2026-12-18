namespace FurkanVet.Models.Entities;

public class VeterinaryService
{
    public int VeterinaryId { get; set; }
    public Veterinary Veterinary { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
}
