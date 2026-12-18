namespace FurkanVet.Models.Enums;

public enum AppointmentStatus
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

public static class AppointmentStatusExtensions
{
    public static string ToTurkishLabel(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "Bekliyor",
        AppointmentStatus.Onaylandi => "Onaylandı",
        AppointmentStatus.Reddedildi => "Reddedildi",
        AppointmentStatus.Tamamlandi => "Tamamlandı",
        AppointmentStatus.IptalEdildi => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToBadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Bekliyor => "vc-badge vc-badge-pending",
        AppointmentStatus.Onaylandi => "vc-badge vc-badge-approved",
        AppointmentStatus.Reddedildi => "vc-badge vc-badge-rejected",
        AppointmentStatus.Tamamlandi => "vc-badge vc-badge-completed",
        AppointmentStatus.IptalEdildi => "vc-badge vc-badge-cancelled",
        _ => "vc-badge"
    };

    public static bool BlocksTimeSlot(this AppointmentStatus status) =>
        status is AppointmentStatus.Bekliyor or AppointmentStatus.Onaylandi or AppointmentStatus.Tamamlandi;
}
