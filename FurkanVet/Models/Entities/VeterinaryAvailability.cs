using System.ComponentModel.DataAnnotations;

namespace FurkanVet.Models.Entities;

public class VeterinaryAvailability
{
    public int Id { get; set; }

    public int VeterinaryId { get; set; }
    public Veterinary Veterinary { get; set; } = null!;

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeSpan StartTime { get; set; }

    [Required]
    public TimeSpan EndTime { get; set; }
}
