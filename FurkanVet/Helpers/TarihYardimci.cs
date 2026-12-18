namespace FurkanVet.Helpers;

public static class TarihYardimci
{
    public static string GetDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => day.ToString()
    };

    public static IReadOnlyList<(DayOfWeek Day, string Name)> OrderedDays { get; } =
    [
        (DayOfWeek.Monday, "Pazartesi"),
        (DayOfWeek.Tuesday, "Salı"),
        (DayOfWeek.Wednesday, "Çarşamba"),
        (DayOfWeek.Thursday, "Perşembe"),
        (DayOfWeek.Friday, "Cuma"),
        (DayOfWeek.Saturday, "Cumartesi"),
        (DayOfWeek.Sunday, "Pazar")
    ];
}
