using FurkanVet.DTOs;

namespace FurkanVet.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalVeterinarians { get; set; }
    public int TotalPets { get; set; }
    public int PendingAppointments { get; set; }
}

public class VeterinerDashboardViewModel
{
    public string VeterinaryName { get; set; } = string.Empty;
    public int PendingCount { get; set; }
    public int ApprovedCount { get; set; }
    public List<AppointmentDto> UpcomingAppointments { get; set; } = [];
}

public class MemberDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int PetCount { get; set; }
    public int ActiveAppointmentCount { get; set; }
    public int UpcomingVaccineCount { get; set; }
}
