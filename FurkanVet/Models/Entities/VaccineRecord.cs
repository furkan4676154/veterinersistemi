using System.ComponentModel.DataAnnotations;

namespace FurkanVet.Models.Entities;

public class VaccineRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int? VeterinaryId { get; set; }
    public Veterinary? Veterinary { get; set; }

    [Required]
    [StringLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    [Required]
    public DateOnly AppliedDate { get; set; }

    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
