namespace AcademyApp.Client.Services;

// MudDatePicker lavora con DateTime?, l'API con DateOnly.
public static class ConversioniData
{
    public static DateTime? InDateTime(DateOnly? data) => data?.ToDateTime(TimeOnly.MinValue);

    public static DateOnly? InDateOnly(DateTime? data) => data == null ? null : DateOnly.FromDateTime(data.Value);
}
