using System.ComponentModel.DataAnnotations;
using FurkanVet.Models.Enums;

namespace FurkanVet.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;

    public int VeterinaryId { get; set; }
    public Veterinary Veterinary { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    [Required]
    public DateOnly AppointmentDate { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ExaminationNote? ExaminationNote { get; set; }
}
