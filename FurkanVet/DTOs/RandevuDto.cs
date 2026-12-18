using System.ComponentModel.DataAnnotations;
using FurkanVet.Models.Enums;

namespace FurkanVet.DTOs;

public class ExaminationNoteDto
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string? Treatment { get; set; }
    public string? Prescription { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ExaminationNoteCreateDto
{
    [Required(ErrorMessage = "Teşhis bilgisi zorunludur.")]
    [StringLength(500)]
    [Display(Name = "Teşhis")]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Tedavi")]
    public string? Treatment { get; set; }

    [StringLength(500)]
    [Display(Name = "Reçete")]
    public string? Prescription { get; set; }

    [StringLength(500)]
    [Display(Name = "Ek Notlar")]
    public string? Notes { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int VeterinaryId { get; set; }
    public string VeterinaryName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int ServiceDurationMinutes { get; set; }
    public decimal ServicePrice { get; set; }
    public DateOnly AppointmentDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public AppointmentStatus Status { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public ExaminationNoteDto? ExaminationNote { get; set; }
}

public class AppointmentCreateDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner seçimi zorunludur.")]
    [Display(Name = "Veteriner")]
    public int VeterinaryId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Tarih")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Saat")]
    public TimeSpan StartTime { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}

public class AppointmentUpdateDto : AppointmentCreateDto
{
    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Bekliyor;
}

public class AvailableVeterinarySlotDto
{
    public int VeterinaryId { get; set; }
    public string VeterinaryName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public List<string> AvailableTimes { get; set; } = [];
}

public class AvailableSlotsResponseDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public DateOnly Date { get; set; }
    public List<AvailableVeterinarySlotDto> Veterinarians { get; set; } = [];
}
