using System.ComponentModel.DataAnnotations;

namespace FurkanVet.DTOs;

public class VaccineRecordDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string PetSpecies { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int? VeterinaryId { get; set; }
    public string? VeterinaryName { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly AppliedDate { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public string DueStatus { get; set; } = "Güncel"; // "Gecikmiş", "Yaklaşıyor", "Güncel", "Tekrar Yok"
}

public class VaccineUpsertDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Display(Name = "Uygulayan Veteriner")]
    public int? VeterinaryId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [Display(Name = "Uygulama Tarihi")]
    public DateOnly AppliedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }
}

public class PetVaccineScheduleDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string? Breed { get; set; }
    public List<VaccineRecordDto> History { get; set; } = [];
    public List<VaccineRecordDto> Upcoming { get; set; } = [];
    public List<VaccineRecordDto> Overdue { get; set; } = [];
}
