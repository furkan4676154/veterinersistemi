using FurkanVet.DTOs;

namespace FurkanVet.ViewModels;

public class VeterinaryFormViewModel
{
    public int? Id { get; set; }
    public VeterinaryUpsertDto Form { get; set; } = new();
    public List<ServiceDto> AllServices { get; set; } = [];
}

public class OwnerOptionViewModel
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public class PetFormViewModel
{
    public int? Id { get; set; }
    public PetUpsertDto Form { get; set; } = new();
    public bool IsAdmin { get; set; }
    public List<OwnerOptionViewModel> Owners { get; set; } = [];
}

public class VaccineFormViewModel
{
    public int? Id { get; set; }
    public VaccineUpsertDto Form { get; set; } = new();
    public List<PetDto> Pets { get; set; } = [];
    public List<VeterinaryDto> Veterinarians { get; set; } = [];
    public bool IsAdmin { get; set; }
}

public class AppointmentFormViewModel
{
    public int? Id { get; set; }
    public AppointmentCreateDto Form { get; set; } = new();
    public List<PetDto> Pets { get; set; } = [];
    public List<ServiceDto> Services { get; set; } = [];
    public List<VeterinaryDto> Veterinarians { get; set; } = [];
}

public class AppointmentEditViewModel
{
    public int Id { get; set; }
    public AppointmentUpdateDto Form { get; set; } = new();
    public List<PetDto> Pets { get; set; } = [];
    public List<ServiceDto> Services { get; set; } = [];
    public List<VeterinaryDto> Veterinarians { get; set; } = [];
}

public class CompleteAppointmentViewModel
{
    public AppointmentDto Appointment { get; set; } = null!;
    public ExaminationNoteCreateDto Note { get; set; } = new();
}

public class AvailabilityManagementViewModel
{
    public VeterinaryDto Veterinary { get; set; } = null!;
    public List<AvailabilityDto> Availabilities { get; set; } = [];
    public AvailabilityCreateDto NewAvailability { get; set; } = new();
}
