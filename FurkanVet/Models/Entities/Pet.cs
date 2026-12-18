using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurkanVet.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Species { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Breed { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    [Range(0.1, 200)]
    public decimal? WeightKg { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
