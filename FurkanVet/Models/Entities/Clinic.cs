using System.ComponentModel.DataAnnotations;

namespace FurkanVet.Models.Entities;

public class Clinic
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    public TimeSpan OpeningTime { get; set; } = new(9, 0, 0);
    public TimeSpan ClosingTime { get; set; } = new(18, 0, 0);

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinary> Veterinarians { get; set; } = new List<Veterinary>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
