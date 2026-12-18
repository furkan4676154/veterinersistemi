using System.ComponentModel.DataAnnotations;

namespace FurkanVet.DTOs;

public class PetDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string? Breed { get; set; }
    public string? Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public decimal? WeightKg { get; set; }
    public string? Notes { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
}

public class PetDetailsDto : PetDto
{
    public List<VaccineRecordDto> Vaccines { get; set; } = [];
    public List<AppointmentDto> Appointments { get; set; } = [];
}

public class PetUpsertDto
{
    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [StringLength(80)]
    [Display(Name = "Cins")]
    public string? Breed { get; set; }

    [StringLength(20)]
    [Display(Name = "Cinsiyet")]
    public string? Gender { get; set; }

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Range(0.1, 200, ErrorMessage = "Ağırlık 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Ağırlık (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }
}
