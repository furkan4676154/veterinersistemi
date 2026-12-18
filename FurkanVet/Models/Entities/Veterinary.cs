using System.ComponentModel.DataAnnotations;

namespace FurkanVet.Models.Entities;

public class Veterinary
{
    public int Id { get; set; }

    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Specialty { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }

    public bool IsActive { get; set; } = true;

    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ICollection<VeterinaryService> VeterinaryServices { get; set; } = new List<VeterinaryService>();
    public ICollection<VeterinaryAvailability> Availabilities { get; set; } = new List<VeterinaryAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
}
