using System.ComponentModel.DataAnnotations;

namespace FurkanVet.Models.Entities;

public class ExaminationNote
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;

    [Required]
    [StringLength(500)]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Treatment { get; set; }

    [StringLength(500)]
    public string? Prescription { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
