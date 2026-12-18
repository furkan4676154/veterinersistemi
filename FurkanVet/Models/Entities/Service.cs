using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FurkanVet.Models.Entities;

public class Service
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(10, 240)]
    public int DurationMinutes { get; set; } = 30;

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 100000)]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public ICollection<VeterinaryService> VeterinaryServices { get; set; } = new List<VeterinaryService>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
